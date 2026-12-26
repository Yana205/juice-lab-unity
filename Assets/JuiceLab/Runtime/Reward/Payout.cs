using System;
using System.Collections.Generic;
using JuiceLab.Core;
using UnityEngine;

namespace JuiceLab
{
    /// <summary>
    /// The payout: the coins that jump out of the chest and fly to the wallet. They are pooled sprites, not particles, because
    /// each one has to land on an exact spot and report that it landed.
    /// </summary>
    public class Payout : MonoBehaviour
    {
        [SerializeField] FeelSettings feel;
        [SerializeField] PerfBudget budget;
        [SerializeField] SpriteRenderer coinPrefab;

        readonly List<SpriteRenderer> flying = new List<SpriteRenderer>();
        Pool<SpriteRenderer> pool;

        FeelValues Feel => feel.Values;

        /// <summary>Coins on screen now.</summary>
        public int Count => flying.Count;

        void Awake() => pool = new Pool<SpriteRenderer>(coinPrefab, transform, budget != null ? budget.maxFlyingCoins : 0);

        /// <summary>Coins jump out of a point and scatter around it.</summary>
        public void Burst(Vector3 from, float seconds)
        {
            Clear();
            int count = Mathf.Min(Feel.coinCount, budget.maxFlyingCoins);
            for (int i = 0; i < count; i++)
            {
                SpriteRenderer coin = pool.Take();
                coin.sortingOrder = SortOrder.FlyingCoin;
                coin.color = Color.white;
                flying.Add(coin);

                // Spread the coins evenly around a circle, then nudge each one, so they never land in a clump.
                float angle = (i + UnityEngine.Random.value * 0.6f) / count * Mathf.PI * 2f;
                float reach = Feel.coinSpread * Mathf.Lerp(0.45f, 1f, UnityEngine.Random.value);
                Vector3 to = from + new Vector3(Mathf.Cos(angle) * reach, Mathf.Sin(angle) * reach * 0.7f + Feel.coinSpread * 0.35f, 0f);
                Transform moved = coin.transform;
                moved.position = from;
                moved.localScale = Vector3.zero;
                Tween.Run(this, seconds, Feel.squashOn ? Ease.OutBack : Ease.OutCubic, t =>
                {
                    moved.position = Vector3.LerpUnclamped(from, to, t);
                    moved.localScale = Vector3.one * Mathf.Clamp01(t * 2.5f);
                });
            }
        }

        /// <summary>
        /// The coins leave one after another for the target. Each landing is reported (how many have landed, of how many);
        /// done is called after the last one.
        /// </summary>
        public void FlyTo(Func<Vector3> target, float seconds, Action<int, int> landed, Action done)
        {
            int total = flying.Count, arrived = 0;
            if (total == 0)
            {
                done?.Invoke();
                return;
            }
            float stagger = Feel.coinStaggerMs / 1000f;
            for (int i = 0; i < total; i++)
            {
                SpriteRenderer coin = flying[i];
                Transform moved = coin.transform;
                // Every second coin swings to the other side, so the stream fans out.
                float height = Feel.coinArcOn ? Feel.coinArcHeight * (i % 2 == 0 ? 1f : -0.45f) : 0f;
                Tween.After(this, i * stagger, () =>
                {
                    Vector3 from = moved.position;
                    Tween.Run(this, seconds, Ease.InQuad,
                        t =>
                        {
                            Vector3 to = target();
                            JuiceMath.CoinArc(from.x, from.y, to.x, to.y, height, t, out float x, out float y);
                            moved.position = new Vector3(x, y, from.z);
                            moved.localScale = Vector3.one * Mathf.Lerp(1f, 0.6f, t);
                        },
                        () =>
                        {
                            flying.Remove(coin);
                            pool.Return(coin);
                            arrived++;
                            landed?.Invoke(arrived, total);
                            if (arrived == total) done?.Invoke();
                        });
                });
            }
        }

        public void Clear()
        {
            StopAllCoroutines();
            foreach (SpriteRenderer coin in flying) pool.Return(coin);
            flying.Clear();
        }
    }
}

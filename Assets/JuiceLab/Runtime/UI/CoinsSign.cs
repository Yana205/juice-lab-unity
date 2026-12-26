using JuiceLab.Core;
using TMPro;
using UnityEngine;

namespace JuiceLab
{
    /// <summary>The wallet in the corner: a coin and a number. The number counts up with easing; the coin jumps for each coin that lands.</summary>
    public class CoinsSign : MonoBehaviour
    {
        [SerializeField] FeelSettings feel;
        [SerializeField] TMP_Text coinsNumber;
        [SerializeField] RectTransform coinsIcon;
        [SerializeField] UiShine coinsShine;

        Coroutine counting, punching, shining;

        /// <summary>The number on screen right now.</summary>
        public int Shown { get; private set; }

        /// <summary>Where flying coins should land, in world units.</summary>
        public Vector3 IconPosition => coinsIcon.position;

        public void SetInstant(int total)
        {
            if (counting != null) StopCoroutine(counting);
            Show(total);
        }

        /// <summary>Counts from the number on screen to a new total. With the counter tick off, it jumps.</summary>
        public void CountUp(int total, float seconds)
        {
            if (counting != null) StopCoroutine(counting);
            if (!feel.Values.counterTickOn || seconds <= 0f)
            {
                Show(total);
                return;
            }
            int from = Shown;
            counting = Tween.Run(this, seconds, Ease.Linear, t => Show(JuiceMath.CounterValue(from, total, t)), () => Show(total), true);
        }

        /// <summary>The coin jumps: one coin landed.</summary>
        public void Punch()
        {
            FeelValues v = feel.Values;
            if (!v.squashOn) return;
            if (punching != null) StopCoroutine(punching);
            punching = Squash.Pop(this, coinsIcon, Vector3.one, v.walletPunch, v.mergePopMs / 1000f);
        }

        /// <summary>A band of light crosses the coin once.</summary>
        public void Sweep(float seconds)
        {
            if (!feel.Values.shineOn || coinsShine == null) return;
            if (shining != null) StopCoroutine(shining);
            shining = Tween.Run(this, seconds, Ease.InOutQuad, t => coinsShine.Position = t, () => coinsShine.Position = 0f, true);
        }

        void Show(int total)
        {
            Shown = total;
            coinsNumber.SetText("{0}", total);
        }
    }
}

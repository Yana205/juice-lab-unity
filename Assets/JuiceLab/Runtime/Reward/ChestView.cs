using JuiceLab.Core;
using UnityEngine;

namespace JuiceLab
{
    /// <summary>
    /// The chest: it drops, lands, rattles, opens and fades. Each move is one small function the RewardDirector calls
    /// with the time from the RewardSequence; the sizes come from the Feel Settings.
    /// The object stands on its base (its origin is the ground), so a squash pushes it into the ground, not into the air.
    /// </summary>
    public class ChestView : MonoBehaviour
    {
        [SerializeField] FeelSettings feel;
        [SerializeField] SpriteRenderer chestBase;
        [SerializeField] SpriteRenderer chestLid;
        [SerializeField] SpriteRenderer chestShadow;

        Vector3 restPosition, lidRest, shadowRest, shadowScale;
        bool measured;

        FeelValues Feel => feel.Values;

        /// <summary>Where coins and the prize come out: the top of the base.</summary>
        public Vector3 Mouth
        {
            get
            {
                Measure();
                return restPosition + Vector3.up * lidRest.y * 0.8f;
            }
        }

        void Awake() => Measure();

        void Measure()
        {
            if (measured) return;
            measured = true;
            restPosition = transform.position;
            lidRest = chestLid.transform.localPosition;
            shadowRest = chestShadow.transform.localPosition;
            shadowScale = chestShadow.transform.localScale;
        }

        public void Hide()
        {
            StopAllCoroutines();
            gameObject.SetActive(false);
        }

        /// <summary>The closed chest, standing still. Used when one step is played on its own.</summary>
        public void ShowAtRest()
        {
            Measure();
            gameObject.SetActive(true);
            StopAllCoroutines();
            transform.position = restPosition;
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one;
            chestLid.transform.localPosition = lidRest;
            chestLid.transform.localRotation = Quaternion.identity;
            chestShadow.transform.localPosition = shadowRest;
            chestShadow.transform.localScale = shadowScale;
            SetAlpha(1f);
        }

        /// <summary>Falls from above to its place, stretched tall while it falls.</summary>
        public void Drop(float seconds)
        {
            ShowAtRest();
            Vector3 from = restPosition + Vector3.up * Feel.chestDropHeight;
            transform.position = from;
            if (Feel.squashOn) Squash.Apply(transform, Vector3.one, Feel.chestOpenStretch);
            Tween.Run(this, seconds, Ease.InQuad, t =>
            {
                transform.position = Vector3.LerpUnclamped(from, restPosition, t);
                // The shadow stays on the ground and grows as the chest comes closer.
                chestShadow.transform.position = restPosition + shadowRest;
                chestShadow.transform.localScale = shadowScale * Mathf.Lerp(0.3f, 1f, t);
            });
        }

        /// <summary>Hits the ground: squashes flat, then springs back.</summary>
        public void Land(float seconds)
        {
            transform.position = restPosition;
            chestShadow.transform.localPosition = shadowRest;
            chestShadow.transform.localScale = shadowScale;
            if (Feel.squashOn) Squash.Settle(this, transform, Vector3.one, -Feel.chestLandSquash, seconds);
            else transform.localScale = Vector3.one;
        }

        /// <summary>A short rattle from side to side: "tap me".</summary>
        public void Rattle(float seconds)
        {
            if (!Feel.anticipationOn) return;
            Tween.Run(this, seconds, Ease.Linear,
                t => transform.localRotation = Quaternion.Euler(0f, 0f, JuiceMath.Rattle(Feel.rattleDegrees, 3f, t)),
                () => transform.localRotation = Quaternion.identity);
        }

        /// <summary>
        /// The lid jumps up and swings open on a hinge at its bottom left corner; the chest stretches with it and settles.
        /// </summary>
        public void Open(float seconds)
        {
            transform.localRotation = Quaternion.identity;
            Vector3 size = chestLid.sprite != null ? chestLid.sprite.bounds.extents : Vector3.zero;
            Vector3 hinge = lidRest + new Vector3(-size.x, -size.y, 0f);
            Tween.Run(this, seconds, Feel.squashOn ? Ease.OutBack : Ease.OutCubic, t =>
            {
                Quaternion swing = Quaternion.Euler(0f, 0f, Feel.lidTilt * t);
                chestLid.transform.localPosition = hinge + swing * (lidRest - hinge) + Vector3.up * (Feel.lidLift * t);
                chestLid.transform.localRotation = swing;
            });
            if (Feel.squashOn) Squash.Settle(this, transform, Vector3.one, Feel.chestOpenStretch, seconds * 1.6f);
        }

        public void FadeOut(float seconds)
        {
            if (!gameObject.activeInHierarchy) return;
            Tween.Run(this, seconds, Ease.InQuad, t => SetAlpha(1f - t), Hide);
        }

        void SetAlpha(float alpha)
        {
            foreach (SpriteRenderer part in new[] { chestBase, chestLid, chestShadow })
            {
                Color color = part.color;
                color.a = alpha;
                part.color = color;
            }
        }
    }
}

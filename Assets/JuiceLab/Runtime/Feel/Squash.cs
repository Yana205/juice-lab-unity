using JuiceLab.Core;
using UnityEngine;

namespace JuiceLab
{
    /// <summary>Squash, stretch and pop for any Transform. The object's own scale is passed in, so effects never drift.</summary>
    public static class Squash
    {
        /// <summary>Grows to (1 + amount) and settles back. For a merged item, a coin landing in the wallet.</summary>
        public static Coroutine Pop(MonoBehaviour host, Transform target, Vector3 restScale, float amount, float seconds)
        {
            return Tween.Run(host, seconds, Ease.Linear,
                t => { if (target != null) target.localScale = restScale * JuiceMath.Punch(amount, t); },
                () => { if (target != null) target.localScale = restScale; });
        }

        /// <summary>
        /// Starts squashed (amount below 0) or stretched (above 0) and springs back to rest.
        /// Width and height trade off, so the object keeps its mass.
        /// </summary>
        public static Coroutine Settle(MonoBehaviour host, Transform target, Vector3 restScale, float amount, float seconds)
        {
            return Tween.Run(host, seconds, Ease.OutElastic,
                t => Apply(target, restScale, amount * (1f - t)),
                () => Apply(target, restScale, 0f));
        }

        /// <summary>Sets a squash (below 0) or stretch (above 0) right now.</summary>
        public static void Apply(Transform target, Vector3 restScale, float amount)
        {
            if (target == null) return;
            JuiceMath.SquashStretch(amount, out float x, out float y);
            target.localScale = new Vector3(restScale.x * x, restScale.y * y, restScale.z);
        }
    }
}

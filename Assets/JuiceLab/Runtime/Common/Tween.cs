using System;
using System.Collections;
using JuiceLab.Core;
using UnityEngine;

namespace JuiceLab
{
    /// <summary>
    /// The one way things move here: a coroutine that feeds an eased 0 to 1 into a function. No tween library,
    /// so the project has no third-party code and every move can be read top to bottom.
    /// </summary>
    public static class Tween
    {
        /// <summary>Calls apply with the eased progress every frame for the given seconds, then done.</summary>
        public static Coroutine Run(MonoBehaviour host, float seconds, Ease ease, Action<float> apply, Action done = null, bool unscaled = false)
        {
            if (host == null || !host.isActiveAndEnabled)
            {
                apply?.Invoke(1f);
                done?.Invoke();
                return null;
            }
            return host.StartCoroutine(Routine(seconds, ease, apply, done, unscaled));
        }

        /// <summary>Calls the action after a delay.</summary>
        public static Coroutine After(MonoBehaviour host, float seconds, Action action) => Run(host, seconds, Ease.Linear, null, action);

        static IEnumerator Routine(float seconds, Ease ease, Action<float> apply, Action done, bool unscaled)
        {
            float elapsed = 0f;
            while (elapsed < seconds)
            {
                apply?.Invoke(Easing.Apply(ease, elapsed / seconds));
                yield return null;
                elapsed += unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
            }
            apply?.Invoke(1f);
            done?.Invoke();
        }
    }
}

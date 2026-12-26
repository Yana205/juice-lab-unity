using System.Collections;
using UnityEngine;

namespace JuiceLab
{
    /// <summary>
    /// Freezes the game for a few frames so a hit feels heavy. It is the only place that sets Time.timeScale:
    /// the Feel Tuner's time-scale slider goes through <see cref="BaseTimeScale"/>, so the two never fight.
    /// </summary>
    public class HitStop : MonoBehaviour
    {
        [SerializeField] FeelSettings feel;

        static float baseTimeScale = 1f;
        static bool frozen;

        /// <summary>The speed the game runs at when it is not frozen. 1 is normal.</summary>
        public static float BaseTimeScale
        {
            get => baseTimeScale;
            set
            {
                baseTimeScale = Mathf.Clamp(value, 0.05f, 3f);
                if (!frozen) Time.timeScale = baseTimeScale;
            }
        }

        public void Freeze(float milliseconds)
        {
            if (!feel.Values.hitStopOn || milliseconds <= 0f || frozen) return;
            StartCoroutine(FreezeFor(milliseconds / 1000f));
        }

        IEnumerator FreezeFor(float seconds)
        {
            frozen = true;
            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(seconds);
            Thaw();
        }

        void OnDisable() => Thaw();

        static void Thaw()
        {
            frozen = false;
            Time.timeScale = baseTimeScale;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay()
        {
            frozen = false;
            baseTimeScale = 1f;
            Time.timeScale = 1f;
        }
    }
}

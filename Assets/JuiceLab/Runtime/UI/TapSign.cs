using TMPro;
using UnityEngine;

namespace JuiceLab
{
    /// <summary>
    /// "Tap to open": shown while the chest waits, breathing slowly so the eye finds it.
    /// It is text in the world, not on a canvas, so it always sits right under the chest on any screen shape.
    /// </summary>
    public class TapSign : MonoBehaviour
    {
        [SerializeField] TMP_Text tapText;
        [Tooltip("Breaths per second.")]
        [Range(0.2f, 4f)] [SerializeField] float pulseSpeed = 1.2f;
        [Tooltip("How much it grows in a breath.")]
        [Range(0f, 0.3f)] [SerializeField] float pulseSize = 0.06f;
        [Tooltip("Seconds to fade in or out.")]
        [Range(0.02f, 1f)] [SerializeField] float fadeSeconds = 0.18f;

        bool shown;

        void Awake() => tapText.alpha = 0f;

        public void Show(bool show) => shown = show;

        void Update()
        {
            tapText.alpha = Mathf.MoveTowards(tapText.alpha, shown ? 1f : 0f, Time.unscaledDeltaTime / fadeSeconds);
            float breath = Mathf.Sin(Time.unscaledTime * pulseSpeed * Mathf.PI * 2f);
            transform.localScale = Vector3.one * (1f + pulseSize * breath);
        }
    }
}

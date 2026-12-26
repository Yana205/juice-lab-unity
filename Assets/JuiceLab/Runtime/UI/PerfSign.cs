using System.Text;
using TMPro;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.UI;

namespace JuiceLab
{
    /// <summary>
    /// The performance overlay: frames per second, draw batches, particles alive and see-through full-screen layers,
    /// each next to its budget and red when over it. Tap it to fold it down to the frame rate.
    /// Batches and SetPass calls come from Unity's profiler counters, which only exist in the Editor and in
    /// development builds; in a release build those two lines say so.
    /// </summary>
    public class PerfSign : MonoBehaviour
    {
        const string Over = "<color=#FF7A6B>", End = "</color>";

        [SerializeField] PerfBudget budget;
        [SerializeField] Particles particles;
        [Tooltip("See-through layers that can cover the whole screen: the dim, the flash, the god rays.")]
        [SerializeField] SpriteRenderer[] fullScreenLayers = new SpriteRenderer[0];
        [SerializeField] TMP_Text perfText;
        [SerializeField] Button perfButton;
        [Tooltip("Seconds between two updates of the text.")]
        [Range(0.1f, 2f)] [SerializeField] float refreshSeconds = 0.25f;

        readonly StringBuilder text = new StringBuilder(160);
        ProfilerRecorder batches, setPass;
        float frameSeconds = 1f / 60f, untilRefresh;
        bool folded;

        /// <summary>Full-screen see-through layers drawn right now. Each one redraws every pixel of the screen.</summary>
        public int FullScreenLayers
        {
            get
            {
                int count = 0;
                foreach (SpriteRenderer layer in fullScreenLayers)
                    if (layer != null && layer.enabled && layer.gameObject.activeInHierarchy && layer.color.a > 0.01f) count++;
                return count;
            }
        }

        void OnEnable()
        {
            batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            setPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            if (perfButton != null) perfButton.onClick.AddListener(Fold);
        }

        void OnDisable()
        {
            batches.Dispose();
            setPass.Dispose();
            if (perfButton != null) perfButton.onClick.RemoveListener(Fold);
        }

        void Fold()
        {
            folded = !folded;
            untilRefresh = 0f;
        }

        void Update()
        {
            frameSeconds = Mathf.Lerp(frameSeconds, Time.unscaledDeltaTime, 0.08f);
            untilRefresh -= Time.unscaledDeltaTime;
            if (untilRefresh > 0f) return;
            untilRefresh = refreshSeconds;
            perfText.SetText(Describe());
        }

        StringBuilder Describe()
        {
            text.Clear();
            float fps = 1f / Mathf.Max(0.0001f, frameSeconds);
            Line(fps < budget.targetFps * 0.9f).Append(Mathf.RoundToInt(fps)).Append(" fps  ")
                .Append((frameSeconds * 1000f).ToString("0.0")).Append(" ms").Append(End);
            if (folded) return text;

            bool counters = batches.Valid && batches.LastValue > 0;
            if (counters)
            {
                text.Append('\n');
                Line(setPass.LastValue > budget.maxSetPassCalls).Append("setpass ").Append(setPass.LastValue).Append('/').Append(budget.maxSetPassCalls).Append(End);
                text.Append("  ");
                Line(batches.LastValue > budget.maxBatches).Append("batches ").Append(batches.LastValue).Append('/').Append(budget.maxBatches).Append(End);
            }
            else
            {
                text.Append("\nsetpass, batches: development build only");
            }

            int alive = particles != null ? particles.Alive : 0;
            text.Append('\n');
            Line(alive > budget.maxParticlesAlive).Append("particles ").Append(alive).Append('/').Append(budget.maxParticlesAlive).Append(End);
            if (particles != null && particles.Dropped > 0) text.Append("  cut ").Append(particles.Dropped);

            int layers = FullScreenLayers;
            text.Append('\n');
            Line(layers > budget.maxFullScreenLayers).Append("full-screen layers ").Append(layers).Append('/').Append(budget.maxFullScreenLayers).Append(End);
            return text;
        }

        StringBuilder Line(bool over) => text.Append(over ? Over : "<color=#FFFFFF>");
    }
}

using System;
using System.Collections.Generic;
using JuiceLab.Core;
using UnityEngine;

namespace JuiceLab
{
    /// <summary>
    /// Plays the reward moment from the RewardSequence asset. Every frame it asks the timeline which steps are due
    /// and runs each one: a step is one short call into a view, an effect or a sound. The "when" comes from the
    /// sequence, the "how much" from the Feel Settings, so this file holds no numbers of its own.
    /// The moment has two parts: Arrive plays when the chest appears and then waits; Open plays from the tap.
    /// </summary>
    public class RewardDirector : MonoBehaviour
    {
        [SerializeField] RewardSequence sequence;
        [SerializeField] FeelSettings feel;
        [Header("The stage")]
        [SerializeField] ChestView chest;
        [SerializeField] PrizeView prize;
        [SerializeField] Payout payout;
        [SerializeField] GodRays godRays;
        [SerializeField] SpriteRenderer stageDim;
        [SerializeField] SpriteRenderer stageFlash;
        [Header("Shared effects")]
        [SerializeField] Particles particles;
        [SerializeField] ScreenShake screenShake;
        [SerializeField] HitStop hitStop;
        [SerializeField] AudioManager sound;

        readonly List<RewardStep> due = new List<RewardStep>();
        RewardTimeline timeline;
        RewardPhase phase;
        float elapsedMs, lastMs, tapAllowedMs, rattleTimerMs;
        bool running, rattling, previewing;
        Coroutine raysFade, previewEnd;

        /// <summary>The tap prompt should show (true) or hide (false).</summary>
        public event Action<bool> PromptChanged;
        /// <summary>The player tapped and the chest is opening: pay the reward now.</summary>
        public event Action Opened;
        /// <summary>One coin reached the wallet.</summary>
        public event Action CoinLanded;
        /// <summary>The wallet number should count up over this many seconds.</summary>
        public event Action<float> CounterRequested;
        /// <summary>The whole moment is over.</summary>
        public event Action Finished;
        /// <summary>A single step played from the Feel Tuner is over.</summary>
        public event Action PreviewEnded;

        /// <summary>Where the wallet is, in world units. Asked every frame, so coins still land if the screen turns.</summary>
        public Func<Vector3> WalletPosition { get; set; } = () => Vector3.zero;

        public bool IsPlaying => running;
        public bool IsPreviewing => previewing;
        public bool WaitingForTap => running && phase == RewardPhase.Arrive && elapsedMs >= tapAllowedMs;
        public RewardSequence Sequence => sequence;

        FeelValues Feel => feel.Values;

        void Start() => HideStage();

        /// <summary>Starts the moment: the chest arrives and waits for a tap.</summary>
        public void Play()
        {
            EndPreview(false);
            HideStage();
            timeline = sequence.ToTimeline(); // read again each time, so a retimed asset applies to the next reward
            tapAllowedMs = timeline.TryGet(RewardStepKind.ChestLand, out RewardStep land) ? land.EndMs : 0f;
            StartPhase(RewardPhase.Arrive);
            running = true;
        }

        /// <summary>The player's tap. Returns true when it opened the chest.</summary>
        public bool Tap()
        {
            if (!WaitingForTap) return false;
            rattling = false;
            PromptChanged?.Invoke(false);
            StartPhase(RewardPhase.Open);
            Opened?.Invoke();
            return true;
        }

        /// <summary>Plays one step on its own, for tuning it in the Feel Tuner.</summary>
        public void PlayStep(RewardStepKind kind)
        {
            if (running) return;
            RewardTimeline preview = sequence.ToTimeline();
            if (!preview.TryGet(kind, out RewardStep step)) return;

            EndPreview(false);
            HideStage();
            previewing = true;
            if (kind != RewardStepKind.ChestDrop && kind != RewardStepKind.Dim) chest.ShowAtRest();
            if (kind == RewardStepKind.PrizeShine) prize.Reveal(chest.Mouth, 0.01f);
            if (kind == RewardStepKind.Dismiss) SetAlpha(stageDim, Feel.dimOn ? Feel.dimAlpha : 0f);
            if (kind == RewardStepKind.Anticipation) chest.Rattle(RattleSeconds);
            if (kind == RewardStepKind.CoinsFly)
            {
                // Coins need to be out of the chest before they can fly: burst them first, then play the step.
                payout.Burst(chest.Mouth, PreviewLeadSeconds * 0.75f);
                Tween.After(this, PreviewLeadSeconds, () => Run(step));
            }
            else
            {
                Run(step);
            }

            float life = Mathf.Max(step.DurationMs, 500f) / 1000f + 0.8f;
            if (kind == RewardStepKind.CoinsFly) life += Feel.coinCount * Feel.coinStaggerMs / 1000f;
            previewEnd = Tween.After(this, life, () => EndPreview(true));
        }

        /// <summary>Stops everything and clears the stage.</summary>
        public void Cancel()
        {
            EndPreview(false);
            running = false;
            HideStage();
        }

        const float PreviewLeadSeconds = 0.2f;

        float RattleSeconds => Mathf.Min(0.45f, Feel.rattleEveryMs / 1000f);

        void StartPhase(RewardPhase next)
        {
            phase = next;
            elapsedMs = 0f;
            lastMs = -1f;
            rattleTimerMs = 0f;
        }

        void Update()
        {
            if (!running) return;
            elapsedMs += Time.deltaTime * 1000f;

            due.Clear();
            timeline.Due(phase, lastMs, elapsedMs, due);
            lastMs = elapsedMs;
            foreach (RewardStep step in due) Run(step);

            if (phase == RewardPhase.Arrive)
            {
                if (!rattling) return;
                rattleTimerMs -= Time.deltaTime * 1000f;
                if (rattleTimerMs > 0f) return;
                rattleTimerMs = Feel.rattleEveryMs;
                chest.Rattle(RattleSeconds);
                if (Feel.anticipationOn) sound.Play(SoundId.Rattle, 1f, 0.6f);
            }
            else if (elapsedMs >= timeline.PhaseLengthMs(RewardPhase.Open))
            {
                running = false;
                HideStage();
                Finished?.Invoke();
            }
        }

        /// <summary>One step of the sequence. Each case is one layer of juice; its switch is in the Feel Settings.</summary>
        void Run(RewardStep step)
        {
            float seconds = step.DurationMs / 1000f;
            switch (step.Kind)
            {
                case RewardStepKind.Dim:
                    if (Feel.dimOn) Fade(stageDim, 0f, Feel.dimAlpha, seconds);
                    break;
                case RewardStepKind.ChestDrop:
                    chest.Drop(seconds);
                    break;
                case RewardStepKind.ChestLand:
                    chest.Land(seconds);
                    if (Feel.dustOn) particles.Burst(VfxKind.Dust, chest.transform.position, Feel.dustCount);
                    screenShake.Shake(0.45f, seconds);
                    sound.Play(SoundId.ChestLand);
                    break;
                case RewardStepKind.GodRays:
                    if (Feel.raysOn) FadeRays(0f, 1f, seconds);
                    break;
                case RewardStepKind.Anticipation:
                    rattling = true;
                    break;
                case RewardStepKind.TapPrompt:
                    PromptChanged?.Invoke(true);
                    break;
                case RewardStepKind.HitStop:
                    hitStop.Freeze(step.DurationMs);
                    break;
                case RewardStepKind.LidOpen:
                    chest.Open(seconds);
                    sound.Play(SoundId.ChestOpen);
                    break;
                case RewardStepKind.Flash:
                    if (Feel.flashOn) Fade(stageFlash, Feel.flashAlpha, 0f, seconds);
                    break;
                case RewardStepKind.ScreenShake:
                    screenShake.Shake(1f, seconds);
                    break;
                case RewardStepKind.CoinBurst:
                    if (Feel.coinsOn) payout.Burst(chest.Mouth, seconds);
                    break;
                case RewardStepKind.Sparkles:
                    if (!Feel.sparklesOn) break;
                    particles.Burst(VfxKind.Sparkle, chest.Mouth, Feel.sparkleCount);
                    particles.Burst(VfxKind.CoinBurst, chest.Mouth, Feel.coinBurstCount);
                    break;
                case RewardStepKind.PrizeReveal:
                    prize.Reveal(chest.Mouth, seconds);
                    sound.Play(SoundId.Prize);
                    break;
                case RewardStepKind.PrizeShine:
                    prize.Shine(seconds);
                    break;
                case RewardStepKind.CoinsFly:
                    payout.FlyTo(WalletPosition, seconds, OnCoinLanded, null);
                    break;
                case RewardStepKind.CounterTick:
                    CounterRequested?.Invoke(seconds);
                    break;
                case RewardStepKind.Dismiss:
                    chest.FadeOut(seconds);
                    prize.FadeOut(seconds);
                    FadeRays(godRays.Fade, 0f, seconds);
                    Fade(stageDim, stageDim.color.a, 0f, seconds);
                    sound.Play(SoundId.Dismiss, 1f, 0.5f);
                    break;
            }
        }

        void OnCoinLanded(int landed, int total)
        {
            // Each coin sounds a little higher than the one before: the classic rising coin run.
            sound.Play(SoundId.Coin, 1f + 0.5f * landed / Mathf.Max(1, total), 0.8f);
            CoinLanded?.Invoke();
        }

        void EndPreview(bool tell)
        {
            if (previewEnd != null) StopCoroutine(previewEnd);
            previewEnd = null;
            if (!previewing) return;
            previewing = false;
            HideStage();
            PromptChanged?.Invoke(false);
            if (tell) PreviewEnded?.Invoke();
        }

        void HideStage()
        {
            StopAllCoroutines();
            raysFade = null;
            rattling = false;
            chest.Hide();
            prize.Hide();
            payout.Clear();
            godRays.SetFade(0f);
            SetAlpha(stageDim, 0f);
            SetAlpha(stageFlash, 0f);
        }

        void FadeRays(float from, float to, float seconds)
        {
            if (raysFade != null) StopCoroutine(raysFade);
            raysFade = Tween.Run(this, seconds, Ease.OutQuad, t => godRays.SetFade(Mathf.Lerp(from, to, t)));
        }

        void Fade(SpriteRenderer layer, float from, float to, float seconds)
        {
            Tween.Run(this, seconds, Ease.OutQuad, t => SetAlpha(layer, Mathf.Lerp(from, to, t)));
        }

        /// <summary>A layer with no alpha is switched off, so a hidden full-screen layer costs no overdraw.</summary>
        static void SetAlpha(SpriteRenderer layer, float alpha)
        {
            Color color = layer.color;
            color.a = alpha;
            layer.color = color;
            layer.enabled = alpha > 0.001f;
        }
    }
}

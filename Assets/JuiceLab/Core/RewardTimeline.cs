using System;
using System.Collections.Generic;
using System.Linq;

namespace JuiceLab.Core
{
    /// <summary>The reward plays in two parts: the chest arrives and waits, then the player taps and it opens.</summary>
    public enum RewardPhase { Arrive, Open }

    /// <summary>One layer of the reward moment. Each can be timed, switched off, or played alone.</summary>
    public enum RewardStepKind
    {
        Dim, ChestDrop, ChestLand, GodRays, Anticipation, TapPrompt,
        HitStop, LidOpen, Flash, ScreenShake, CoinBurst, Sparkles, PrizeReveal, PrizeShine, CoinsFly, CounterTick, Dismiss,
    }

    /// <summary>One timed step: what, in which part, when it starts and how long it takes, in milliseconds.</summary>
    public readonly struct RewardStep
    {
        public readonly RewardStepKind Kind;
        public readonly RewardPhase Phase;
        public readonly float StartMs;
        public readonly float DurationMs;

        public float EndMs => StartMs + DurationMs;

        public RewardStep(RewardStepKind kind, RewardPhase phase, float startMs, float durationMs)
        {
            Kind = kind;
            Phase = phase;
            StartMs = startMs;
            DurationMs = durationMs;
        }
    }

    /// <summary>
    /// The reward moment as data: a list of timed steps. The director asks which steps are due and plays them,
    /// so retiming the moment never needs code. Plain C#, tested without Unity.
    /// </summary>
    public sealed class RewardTimeline
    {
        static readonly RewardStepKind[] ArriveOnly =
        {
            RewardStepKind.Dim, RewardStepKind.ChestDrop, RewardStepKind.ChestLand, RewardStepKind.Anticipation, RewardStepKind.TapPrompt,
        };

        static readonly RewardStepKind[] OpenOnly =
        {
            RewardStepKind.HitStop, RewardStepKind.LidOpen, RewardStepKind.Flash, RewardStepKind.CoinBurst,
            RewardStepKind.PrizeReveal, RewardStepKind.PrizeShine, RewardStepKind.CoinsFly, RewardStepKind.CounterTick, RewardStepKind.Dismiss,
        };

        readonly List<RewardStep> steps;

        public IReadOnlyList<RewardStep> Steps => steps;

        public RewardTimeline(IEnumerable<RewardStep> steps)
        {
            this.steps = (steps ?? throw new ArgumentNullException(nameof(steps)))
                .OrderBy(s => s.Phase).ThenBy(s => s.StartMs).ThenBy(s => s.Kind).ToList();
        }

        /// <summary>How long a part lasts: the end of its last step.</summary>
        public float PhaseLengthMs(RewardPhase phase)
        {
            float length = 0f;
            foreach (RewardStep step in steps)
                if (step.Phase == phase) length = Math.Max(length, step.EndMs);
            return length;
        }

        /// <summary>Both parts together, not counting the wait for the tap.</summary>
        public float TotalMs => PhaseLengthMs(RewardPhase.Arrive) + PhaseLengthMs(RewardPhase.Open);

        public bool TryGet(RewardStepKind kind, out RewardStep step)
        {
            foreach (RewardStep s in steps)
                if (s.Kind == kind)
                {
                    step = s;
                    return true;
                }
            step = default;
            return false;
        }

        /// <summary>
        /// The steps of a part that start in the time window: after fromMs and up to toMs (toMs included).
        /// Called every frame with the last and the current time, each step comes out exactly once. Start with fromMs = -1.
        /// </summary>
        public void Due(RewardPhase phase, float fromMs, float toMs, List<RewardStep> into)
        {
            foreach (RewardStep step in steps)
            {
                if (step.Phase != phase) continue;
                if (step.StartMs > fromMs && step.StartMs <= toMs) into.Add(step);
            }
        }

        /// <summary>The same timeline, faster (speed above 1) or slower.</summary>
        public RewardTimeline Scaled(float speed)
        {
            if (speed <= 0f) throw new ArgumentOutOfRangeException(nameof(speed));
            return new RewardTimeline(steps.Select(s => new RewardStep(s.Kind, s.Phase, s.StartMs / speed, s.DurationMs / speed)));
        }

        /// <summary>What is wrong with the timing, in words an artist can act on. Empty when it is fine.</summary>
        public List<string> Problems()
        {
            var problems = new List<string>();
            foreach (RewardStep step in steps)
            {
                if (step.StartMs < 0f) problems.Add($"{step.Kind} starts before 0 ms.");
                if (step.DurationMs < 0f) problems.Add($"{step.Kind} has a negative duration.");
                if (step.Phase == RewardPhase.Open && Array.IndexOf(ArriveOnly, step.Kind) >= 0)
                    problems.Add($"{step.Kind} belongs in the Arrive part, before the tap.");
                if (step.Phase == RewardPhase.Arrive && Array.IndexOf(OpenOnly, step.Kind) >= 0)
                    problems.Add($"{step.Kind} belongs in the Open part, after the tap.");
            }
            foreach (var same in steps.GroupBy(s => s.Kind).Where(g => g.Count() > 1))
                problems.Add($"{same.Key} is listed {same.Count()} times; keep one.");

            Before(RewardStepKind.ChestDrop, RewardStepKind.ChestLand, "The chest lands after it drops.", problems);
            Before(RewardStepKind.LidOpen, RewardStepKind.CoinBurst, "Coins burst out after the lid starts to open.", problems);
            Before(RewardStepKind.CoinBurst, RewardStepKind.CoinsFly, "Coins fly to the wallet after they burst out.", problems);
            Before(RewardStepKind.CoinsFly, RewardStepKind.CounterTick, "The counter ticks after the first coins leave.", problems);

            if (TryGet(RewardStepKind.Dismiss, out RewardStep dismiss))
                foreach (RewardStep step in steps)
                    if (step.Phase == RewardPhase.Open && step.Kind != RewardStepKind.Dismiss && step.EndMs > dismiss.StartMs)
                        problems.Add($"{step.Kind} is still playing when Dismiss starts.");
            if (!TryGet(RewardStepKind.LidOpen, out _)) problems.Add("There is no LidOpen step, so the chest never opens.");
            if (!TryGet(RewardStepKind.Dismiss, out _)) problems.Add("There is no Dismiss step, so the reward never ends.");
            return problems;
        }

        void Before(RewardStepKind first, RewardStepKind second, string rule, List<string> problems)
        {
            if (TryGet(first, out RewardStep a) && TryGet(second, out RewardStep b) && a.Phase == b.Phase && b.StartMs < a.StartMs)
                problems.Add(rule);
        }
    }
}

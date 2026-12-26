using System;
using System.Collections.Generic;
using JuiceLab.Core;
using UnityEngine;

namespace JuiceLab
{
    /// <summary>
    /// The reward moment as a list of timed steps. To retime the reward, change the numbers here: no code.
    /// Arrive steps play when the chest appears; Open steps play from the tap. Times are milliseconds from the start
    /// of their part. A step with duration 0 runs until the part ends (the rattle, the tap prompt).
    /// </summary>
    [CreateAssetMenu(menuName = "Juice Lab/Reward Sequence", fileName = "RewardSequence")]
    public class RewardSequence : ScriptableObject
    {
        [Serializable]
        public struct Step
        {
            public RewardStepKind kind;
            public RewardPhase phase;
            [Tooltip("When it starts, in milliseconds from the start of its part.")]
            [Min(0f)] public float startMs;
            [Tooltip("How long it takes, in milliseconds.")]
            [Min(0f)] public float durationMs;
            [Tooltip("What the player sees, in a few words.")]
            public string note;

            public Step(RewardStepKind kind, RewardPhase phase, float startMs, float durationMs, string note)
            {
                this.kind = kind;
                this.phase = phase;
                this.startMs = startMs;
                this.durationMs = durationMs;
                this.note = note;
            }
        }

        [SerializeField] List<Step> steps = new List<Step>();

        public IReadOnlyList<Step> Steps => steps;

        public void SetSteps(IEnumerable<Step> list)
        {
            steps.Clear();
            steps.AddRange(list);
        }

        /// <summary>The same steps as the plain C# timeline the director plays.</summary>
        public RewardTimeline ToTimeline()
        {
            var list = new List<RewardStep>(steps.Count);
            foreach (Step step in steps) list.Add(new RewardStep(step.kind, step.phase, step.startMs, step.durationMs));
            return new RewardTimeline(list);
        }

        /// <summary>The default timing: the one in Docs/BREAKDOWN.md.</summary>
        public static List<Step> DefaultSteps() => new List<Step>
        {
            new Step(RewardStepKind.Dim, RewardPhase.Arrive, 0f, 250f, "The board dims"),
            new Step(RewardStepKind.ChestDrop, RewardPhase.Arrive, 0f, 380f, "The chest falls in, stretched"),
            new Step(RewardStepKind.ChestLand, RewardPhase.Arrive, 380f, 240f, "It lands: squash, dust, thud, small shake"),
            new Step(RewardStepKind.GodRays, RewardPhase.Arrive, 420f, 500f, "Rays fade in behind it"),
            new Step(RewardStepKind.Anticipation, RewardPhase.Arrive, 800f, 0f, "It rattles until the tap"),
            new Step(RewardStepKind.TapPrompt, RewardPhase.Arrive, 900f, 0f, "\"Tap to open\" pulses"),

            new Step(RewardStepKind.HitStop, RewardPhase.Open, 0f, 60f, "The game freezes for 4 frames"),
            new Step(RewardStepKind.LidOpen, RewardPhase.Open, 60f, 260f, "The lid flies up, the chest stretches"),
            new Step(RewardStepKind.Flash, RewardPhase.Open, 60f, 160f, "A white flash"),
            new Step(RewardStepKind.ScreenShake, RewardPhase.Open, 60f, 380f, "The camera shakes"),
            new Step(RewardStepKind.CoinBurst, RewardPhase.Open, 100f, 520f, "Coins jump out and scatter"),
            new Step(RewardStepKind.Sparkles, RewardPhase.Open, 100f, 600f, "Sparkles and small coins"),
            new Step(RewardStepKind.PrizeReveal, RewardPhase.Open, 430f, 750f, "The prize rises and dissolves in"),
            new Step(RewardStepKind.CoinsFly, RewardPhase.Open, 620f, 520f, "Coins arc to the wallet, one after another"),
            new Step(RewardStepKind.CounterTick, RewardPhase.Open, 1140f, 900f, "The wallet number counts up"),
            new Step(RewardStepKind.PrizeShine, RewardPhase.Open, 1250f, 450f, "Light sweeps across the prize"),
            new Step(RewardStepKind.Dismiss, RewardPhase.Open, 2600f, 480f, "Everything fades, back to the board"),
        };
    }
}

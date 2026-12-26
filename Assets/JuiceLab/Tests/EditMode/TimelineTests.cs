using System.Collections.Generic;
using System.Linq;
using JuiceLab.Core;
using JuiceLab.EditorTools;
using NUnit.Framework;
using UnityEditor;

namespace JuiceLab.Tests
{
    /// <summary>The reward's timing: the timeline hands out each step once, on time, and the shipped sequence is sound.</summary>
    public class TimelineTests
    {
        static RewardTimeline Default() => new RewardTimeline(RewardSequence.DefaultSteps()
            .Select(s => new RewardStep(s.kind, s.phase, s.startMs, s.durationMs)));

        [Test]
        public void Due_HandsOutEveryStepExactlyOnce_AtAnyFrameRate([Values(8f, 16.6667f, 33.3333f, 250f)] float frameMs)
        {
            RewardTimeline timeline = Default();
            foreach (RewardPhase phase in new[] { RewardPhase.Arrive, RewardPhase.Open })
            {
                var played = new List<RewardStepKind>();
                var due = new List<RewardStep>();
                float last = -1f, length = timeline.PhaseLengthMs(phase);
                for (float now = 0f; last < length; now += frameMs)
                {
                    due.Clear();
                    timeline.Due(phase, last, now, due);
                    foreach (RewardStep step in due)
                    {
                        Assert.LessOrEqual(step.StartMs, now, $"{step.Kind} played early.");
                        Assert.Greater(step.StartMs + frameMs, now - 0.001f, $"{step.Kind} played more than a frame late.");
                        played.Add(step.Kind);
                    }
                    last = now;
                }
                CollectionAssert.AreEquivalent(timeline.Steps.Where(s => s.Phase == phase).Select(s => s.Kind), played);
            }
        }

        [Test]
        public void Steps_AreSortedByPartThenStart()
        {
            RewardTimeline timeline = Default();
            for (int i = 1; i < timeline.Steps.Count; i++)
            {
                RewardStep a = timeline.Steps[i - 1], b = timeline.Steps[i];
                Assert.IsTrue(a.Phase < b.Phase || (a.Phase == b.Phase && a.StartMs <= b.StartMs));
            }
        }

        [Test]
        public void DefaultTiming_HasNoProblems_AndTheLengthsInTheDocs()
        {
            RewardTimeline timeline = Default();
            CollectionAssert.IsEmpty(timeline.Problems());
            Assert.AreEqual(920f, timeline.PhaseLengthMs(RewardPhase.Arrive), 0.01f);
            Assert.AreEqual(3080f, timeline.PhaseLengthMs(RewardPhase.Open), 0.01f);
            Assert.AreEqual(4000f, timeline.TotalMs, 0.01f);
        }

        [Test]
        public void Scaled_TwiceAsFast_HalvesEveryTime()
        {
            RewardTimeline fast = Default().Scaled(2f);
            Assert.AreEqual(1540f, fast.PhaseLengthMs(RewardPhase.Open), 0.01f);
            Assert.IsTrue(fast.TryGet(RewardStepKind.LidOpen, out RewardStep lid));
            Assert.AreEqual(30f, lid.StartMs, 0.01f);
            Assert.AreEqual(130f, lid.DurationMs, 0.01f);
        }

        [Test]
        public void Problems_NamesWhatAnArtistGotWrong()
        {
            var timeline = new RewardTimeline(new[]
            {
                new RewardStep(RewardStepKind.LidOpen, RewardPhase.Arrive, 0f, 100f),      // wrong part
                new RewardStep(RewardStepKind.CoinsFly, RewardPhase.Open, 100f, 300f),
                new RewardStep(RewardStepKind.CoinBurst, RewardPhase.Open, 400f, 300f),    // bursts after they fly
                new RewardStep(RewardStepKind.Flash, RewardPhase.Open, 0f, 100f),
                new RewardStep(RewardStepKind.Flash, RewardPhase.Open, 50f, 100f),         // twice
                new RewardStep(RewardStepKind.Dismiss, RewardPhase.Open, 500f, 100f),      // while the burst still plays
            });
            List<string> problems = timeline.Problems();
            Assert.IsTrue(problems.Any(p => p.Contains("LidOpen belongs in the Open part")), string.Join("\n", problems));
            Assert.IsTrue(problems.Any(p => p.Contains("Coins fly to the wallet after they burst out")), string.Join("\n", problems));
            Assert.IsTrue(problems.Any(p => p.Contains("Flash is listed 2 times")), string.Join("\n", problems));
            Assert.IsTrue(problems.Any(p => p.Contains("CoinBurst is still playing when Dismiss starts")), string.Join("\n", problems));
        }

        [Test]
        public void Problems_AMissingLidOrDismiss_IsReported()
        {
            var timeline = new RewardTimeline(new[] { new RewardStep(RewardStepKind.ChestDrop, RewardPhase.Arrive, 0f, 300f) });
            List<string> problems = timeline.Problems();
            Assert.AreEqual(2, problems.Count, string.Join("\n", problems));
        }

        /// <summary>The asset in the project, as an artist left it, must still be a reward that can play.</summary>
        [Test]
        public void TheSequenceAsset_HasNoProblems()
        {
            var asset = AssetDatabase.LoadAssetAtPath<RewardSequence>(SceneBuilder.SettingsFolder + "/RewardSequence.asset");
            Assert.IsNotNull(asset, "Run Juice Lab > Rebuild > Everything.");
            Assert.Greater(asset.Steps.Count, 10);
            CollectionAssert.IsEmpty(asset.ToTimeline().Problems());
            Assert.Less(asset.ToTimeline().PhaseLengthMs(RewardPhase.Open), 4000f, "A reward that holds the player over 4 seconds after the tap is too long.");
        }
    }
}

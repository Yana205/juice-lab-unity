using System;
using System.Collections;
using System.IO;
using System.Linq;
using JuiceLab.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace JuiceLab.Tests
{
    /// <summary>
    /// Plays the real scene: merge two items, the order completes, the chest arrives, a tap opens it, the wallet is paid.
    /// Any error in the log fails the test, so this is also the smoke test for every script, shader and prefab in the scene.
    /// Set the environment variable JUICE_LAB_CAPTURE to a folder and the test also saves pictures of each moment
    /// (that is how the pictures in Docs/images are made, with no Editor window open).
    /// </summary>
    public class RewardFlowTests
    {
        const int Width = 720, Height = 1280;
        const int RecordEvery = 3; // one picture every 3 frames: 20 a second

        static string CaptureFolder => Environment.GetEnvironmentVariable("JUICE_LAB_CAPTURE");

        RenderTexture target;
        Camera view;
        int frameNumber;
        bool recording;

        [UnitySetUp]
        public IEnumerator LoadTheScene()
        {
            Time.captureFramerate = 60; // every frame is exactly 1/60 s of game time, however fast the machine is
            yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
            yield return null;
            view = Camera.main;
            target = new RenderTexture(Width, Height, 24);
            view.targetTexture = target; // a phone-shaped picture, whatever the size of the window
            yield return null;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Clean()
        {
            Time.captureFramerate = 0;
            Time.timeScale = 1f;
            if (view != null) view.targetTexture = null;
            if (target != null) target.Release();
            yield return null;
        }

        [UnityTest]
        public IEnumerator MergeFillsTheOrder_TheChestOpens_TheWalletIsPaid()
        {
            GameManager manager = UnityEngine.Object.FindFirstObjectByType<GameManager>();
            GameSession session = manager.Session;
            Assert.AreEqual(0, session.Coins);
            Assert.AreEqual(0, manager.CoinsSign.Shown);
            Capture("01-board");

            recording = true; // from here every third frame is saved, for the animated picture in the README
            yield return Frames(20);
            (int from, int to) = Pair(session.Board, 1);
            MoveOutcome outcome = manager.TryMove(from, to);
            Assert.IsTrue(outcome.OrderCompleted, "The first order asks for one tier 2 item: one merge fills it.");
            yield return Frames(7);
            Capture("02-merge-pop");

            yield return Until(() => manager.Reward.IsPlaying, 3f, "The reward did not start.");
            Assert.IsFalse(manager.TapChest(), "A tap before the chest has landed does nothing.");
            yield return Frames(12);
            Capture("03-chest-drop");
            yield return Until(() => manager.Reward.WaitingForTap, 3f, "The chest never asked for a tap.");
            yield return Frames(75);
            Capture("04-chest-waiting");
            Assert.AreEqual(0, session.Coins, "Nothing is paid before the tap.");

            Assert.IsTrue(manager.TapChest());
            Assert.AreEqual(20, session.Coins, "The rules pay at the tap.");
            Assert.AreEqual(0, manager.CoinsSign.Shown, "The sign catches up later, with the coins.");

            // Pictures at chosen moments after the tap, in milliseconds of game time.
            (int ms, string name)[] moments =
            {
                (130, "05-lid-open-flash"), (400, "06-coin-burst"), (800, "07-prize-dissolve"), (1200, "08-coins-fly"),
                (1450, "09-prize-shine"), (1900, "10-counter-ticks"), (2850, "11-dismiss"),
            };
            int passed = 0;
            foreach ((int ms, string name) in moments)
            {
                yield return GameMilliseconds(ms - passed);
                passed = ms;
                Capture(name);
            }

            yield return Until(() => !manager.Reward.IsPlaying, 5f, "The reward never ended.");
            yield return Frames(20);
            Assert.AreEqual(20, manager.CoinsSign.Shown, "The sign shows what the rules paid.");
            Assert.AreEqual(SessionState.Playing, session.State);
            Assert.AreEqual(3, session.Order.Tier, "The next order is up.");
            Capture("12-next-order");
            recording = false;

            // Replay pays the same reward again without playing up to it.
            manager.ReplayReward();
            yield return Until(() => manager.Reward.WaitingForTap, 3f, "The replayed chest never asked for a tap.");
            Assert.IsTrue(manager.TapChest());
            yield return Until(() => !manager.Reward.IsPlaying, 6f, "The replayed reward never ended.");
            Assert.AreEqual(40, session.Coins);
            Assert.AreEqual(40, manager.CoinsSign.Shown);
        }

        /// <summary>Every preset plays the whole moment without an error, and pays the same coins: juice never changes the rules.</summary>
        [UnityTest]
        public IEnumerator EveryPreset_PlaysTheWholeMoment_AndPaysTheSame()
        {
            GameManager manager = UnityEngine.Object.FindFirstObjectByType<GameManager>();
            FeelSettings feel = Resources.FindObjectsOfTypeAll<FeelSettings>().First();
            FeelValues before = feel.Values.Clone();
            string beforeName = feel.PresetName;
            Assert.GreaterOrEqual(feel.Presets.Count, 4);
            try
            {
                int expected = 0;
                foreach (FeelPreset preset in feel.Presets)
                {
                    feel.Apply(preset);
                    manager.ReplayReward();
                    yield return Until(() => manager.Reward.WaitingForTap, 3f, $"{preset.name}: the chest never asked for a tap.");
                    yield return Frames(30);
                    Assert.IsTrue(manager.TapChest());
                    yield return GameMilliseconds(800);
                    Capture("preset-" + preset.name.ToLowerInvariant().Replace(' ', '-'));
                    yield return Until(() => !manager.Reward.IsPlaying, 6f, $"{preset.name}: the reward never ended.");
                    expected += 20;
                    Assert.AreEqual(expected, manager.Session.Coins, preset.name);
                    Assert.AreEqual(expected, manager.CoinsSign.Shown, preset.name);
                }
            }
            finally
            {
                feel.Apply(before, beforeName);
            }
        }

        /// <summary>Each step can be played alone, as the Feel Tuner's "Play single step" does.</summary>
        [UnityTest]
        public IEnumerator EveryStep_PlaysOnItsOwn()
        {
            GameManager manager = UnityEngine.Object.FindFirstObjectByType<GameManager>();
            foreach (RewardStepKind kind in Enum.GetValues(typeof(RewardStepKind)))
            {
                manager.Reward.PlayStep(kind);
                Assert.IsTrue(manager.Reward.IsPreviewing, kind.ToString());
                yield return Until(() => !manager.Reward.IsPreviewing, 8f, $"{kind}: the preview never ended.");
            }
            Assert.AreEqual(0, manager.Session.Coins, "A preview pays nothing.");
            Assert.AreEqual(0, manager.CoinsSign.Shown);
        }

        /// <summary>The particle cap holds even when far more is asked for.</summary>
        [UnityTest]
        public IEnumerator Particles_NeverPassTheBudget()
        {
            Particles particles = UnityEngine.Object.FindFirstObjectByType<Particles>();
            int started = 0;
            for (int i = 0; i < 20; i++) started += particles.Burst(VfxKind.Sparkle, Vector3.zero, 40) + particles.Burst(VfxKind.Dust, Vector3.zero, 40);
            yield return null;
            Assert.LessOrEqual(particles.Alive, particles.Max);
            Assert.LessOrEqual(started, particles.Max);
            Assert.Greater(particles.Dropped, 0);
        }

        /// <summary>Close-ups of each shader at three points of its effect. Only saves pictures; it asserts that nothing errors.</summary>
        [UnityTest]
        public IEnumerator Shaders_PlayAlone_ForTheCloseUps()
        {
            GameManager manager = UnityEngine.Object.FindFirstObjectByType<GameManager>();
            RewardSequence sequence = manager.Reward.Sequence;
            float reveal = sequence.Steps.First(s => s.kind == RewardStepKind.PrizeReveal).durationMs;
            float shine = sequence.Steps.First(s => s.kind == RewardStepKind.PrizeShine).durationMs;

            manager.Reward.PlayStep(RewardStepKind.PrizeReveal);
            for (int i = 1; i <= 3; i++)
            {
                yield return GameMilliseconds(reveal * 0.22f);
                Capture("shader-dissolve-" + i);
            }
            yield return Until(() => !manager.Reward.IsPreviewing, 8f, "The preview never ended.");

            manager.Reward.PlayStep(RewardStepKind.PrizeShine);
            for (int i = 1; i <= 3; i++)
            {
                yield return GameMilliseconds(shine * 0.25f);
                Capture("shader-shine-" + i);
            }
            yield return Until(() => !manager.Reward.IsPreviewing, 8f, "The preview never ended.");

            manager.Reward.PlayStep(RewardStepKind.GodRays);
            yield return GameMilliseconds(700f);
            Capture("shader-rays");
            yield return Until(() => !manager.Reward.IsPreviewing, 8f, "The preview never ended.");
        }

        static (int from, int to) Pair(MergeBoard board, int tier)
        {
            int[] cells = Enumerable.Range(0, board.CellCount).Where(i => board[i] == tier).Take(2).ToArray();
            Assert.AreEqual(2, cells.Length);
            return (cells[0], cells[1]);
        }

        IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return Frame();
        }

        IEnumerator GameMilliseconds(float ms)
        {
            float until = Time.time + ms / 1000f;
            int guard = 0;
            while (Time.time < until && guard++ < 100000) yield return Frame();
        }

        /// <summary>Waits one frame, and saves it when recording.</summary>
        object Frame()
        {
            if (recording && !string.IsNullOrEmpty(CaptureFolder) && frameNumber++ % RecordEvery == 0)
                Save(Path.Combine(CaptureFolder, "frames"), (frameNumber / RecordEvery).ToString("0000"));
            return null;
        }

        IEnumerator Until(Func<bool> done, float gameSeconds, string otherwise)
        {
            float until = Time.unscaledTime + gameSeconds;
            while (!done())
            {
                Assert.Less(Time.unscaledTime, until, otherwise);
                yield return Frame();
            }
        }

        void Capture(string name)
        {
            if (!string.IsNullOrEmpty(CaptureFolder)) Save(CaptureFolder, name);
        }

        void Save(string folder, string name)
        {
            Directory.CreateDirectory(folder);
            view.Render();
            RenderTexture.active = target;
            var picture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            picture.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(folder, $"{name}.png"), picture.EncodeToPNG());
            UnityEngine.Object.Destroy(picture);
        }
    }
}

using System.IO;
using System.Linq;
using System.Reflection;
using JuiceLab.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace JuiceLab.Tests
{
    /// <summary>The feel data: presets survive saving and loading, the four starters exist, and Play never keeps a change by accident.</summary>
    public class FeelDataTests
    {
        static FeelSettings Settings => AssetDatabase.LoadAssetAtPath<FeelSettings>(SceneBuilder.SettingsFolder + "/FeelSettings.asset");

        [Test]
        public void Values_SurviveARoundTripThroughJson()
        {
            var values = new FeelValues { mergePop = 0.77f, coinCount = 19, hitStopOn = false, dissolveEdgeColor = new Color(3f, 0.5f, 0.25f, 1f) };
            var back = JsonUtility.FromJson<FeelValues>(JsonUtility.ToJson(values));
            Assert.IsTrue(values.SameAs(back));
            Assert.AreEqual(0.77f, back.mergePop);
            Assert.AreEqual(19, back.coinCount);
            Assert.IsFalse(back.hitStopOn);
            Assert.AreEqual(3f, back.dissolveEdgeColor.r, "Colours above 1 (HDR) must not be clamped.");
        }

        [Test]
        public void Clone_SharesNothingWithTheOriginal()
        {
            var values = new FeelValues();
            FeelValues copy = values.Clone();
            copy.coinCount = 1;
            Assert.AreNotEqual(values.coinCount, copy.coinCount);
            Assert.IsFalse(values.SameAs(copy));
        }

        [Test]
        public void APresetAsset_SurvivesSavingAndLoading()
        {
            const string path = "Assets/__FeelDataTest.asset";
            try
            {
                var preset = ScriptableObject.CreateInstance<FeelPreset>();
                preset.values = FeelPresets.All().First(p => p.name == "Over the top").values.Clone();
                AssetDatabase.CreateAsset(preset, path);
                AssetDatabase.SaveAssets();
                Resources.UnloadAsset(preset);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

                var loaded = AssetDatabase.LoadAssetAtPath<FeelPreset>(path);
                Assert.IsTrue(loaded.values.SameAs(FeelPresets.All().First(p => p.name == "Over the top").values));
            }
            finally
            {
                AssetDatabase.DeleteAsset(path);
            }
        }

        [Test]
        public void TheFourStarterPresets_Exist_AndAreInTheSettings()
        {
            Assert.IsNotNull(Settings, "Run Juice Lab > Rebuild > Everything.");
            string[] names = Settings.Presets.Where(p => p != null).Select(p => p.name).ToArray();
            foreach (string wanted in new[] { "Flat", "Subtle", "Casual mobile", "Over the top" })
                CollectionAssert.Contains(names, wanted);
        }

        [Test]
        public void Flat_HasEveryLayerOff_AndOverTheTop_HasEveryLayerOn()
        {
            FieldInfo[] switches = typeof(FeelValues).GetFields().Where(f => f.FieldType == typeof(bool)).ToArray();
            Assert.Greater(switches.Length, 10);
            FeelValues flat = FeelPresets.All().First(p => p.name == "Flat").values;
            FeelValues top = FeelPresets.All().First(p => p.name == "Over the top").values;
            foreach (FieldInfo field in switches)
            {
                Assert.IsFalse((bool)field.GetValue(flat), $"Flat: {field.Name}");
                Assert.IsTrue((bool)field.GetValue(top), $"Over the top: {field.Name}");
            }
        }

        /// <summary>The Feel Tuner finds its layer toggles by this rule, and the README states it.</summary>
        [Test]
        public void EverySwitch_EndsInOn_AndHasATooltip()
        {
            foreach (FieldInfo field in typeof(FeelValues).GetFields())
            {
                Assert.IsNotNull(field.GetCustomAttribute<TooltipAttribute>(), $"{field.Name} needs a tooltip: it is the artist's documentation.");
                if (field.FieldType == typeof(bool)) StringAssert.EndsWith("On", field.Name);
            }
        }

        [Test]
        public void ApplyingAPreset_TakesItsValues_AndItsName()
        {
            var settings = ScriptableObject.CreateInstance<FeelSettings>();
            var preset = ScriptableObject.CreateInstance<FeelPreset>();
            preset.name = "Loud";
            preset.values.coinCount = 23;

            settings.Apply(preset);
            preset.values.coinCount = 2; // the settings hold a copy, not the preset's own values

            Assert.AreEqual(23, settings.Values.coinCount);
            Assert.AreEqual("Loud", settings.PresetName);
            Object.DestroyImmediate(settings);
            Object.DestroyImmediate(preset);
        }

        /// <summary>The Feel Tuner's rule: a change made in Play goes back when Play stops, unless Save was pressed.</summary>
        [Test]
        public void Snapshot_PutsBackWhatWasChanged_UnlessItWasSaved()
        {
            FeelSettings settings = Settings;
            FeelValues original = settings.Values.Clone();
            string originalPreset = settings.PresetName;
            try
            {
                // Play starts: remember. Change. Play stops: the change is gone.
                FeelSnapshot.Take(settings);
                settings.Values.coinCount = original.coinCount == 3 ? 4 : 3;
                Assert.IsTrue(FeelSnapshot.IsChanged(settings));
                Assert.IsTrue(FeelSnapshot.Restore(settings));
                Assert.IsTrue(settings.Values.SameAs(original));

                // Change, then Save: the change is what comes back.
                settings.Values.coinCount = original.coinCount == 3 ? 4 : 3;
                FeelSnapshot.Take(settings); // what Save does to the memory, without writing the asset to disk
                settings.Values.coinCount = 1;
                FeelSnapshot.Restore(settings);
                Assert.AreEqual(original.coinCount == 3 ? 4 : 3, settings.Values.coinCount);
            }
            finally
            {
                settings.Apply(original, originalPreset);
                FeelSnapshot.Forget();
            }
        }
    }
}

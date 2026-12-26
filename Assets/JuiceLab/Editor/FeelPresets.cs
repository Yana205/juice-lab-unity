using System.Collections.Generic;
using System.Reflection;

namespace JuiceLab.EditorTools
{
    /// <summary>
    /// The four presets the project starts with, written out once so they can be rebuilt. After that they are plain
    /// assets in Settings/Presets: tune them there or in the Feel Tuner, this file is not read again.
    /// </summary>
    public static class FeelPresets
    {
        public const string Default = "Casual mobile";

        public readonly struct Starter
        {
            public readonly string name, note;
            public readonly FeelValues values;

            public Starter(string name, string note, FeelValues values)
            {
                this.name = name;
                this.note = note;
                this.values = values;
            }
        }

        public static List<Starter> All() => new List<Starter>
        {
            new Starter("Flat", "Every layer off. The same reward with no juice: the \"before\" picture.", Flat()),
            new Starter("Subtle", "Every layer on but quiet. For a calm, premium feel.", Subtle()),
            new Starter(Default, "The default: clear and bouncy, sized for a casual merge or match game on a phone.", new FeelValues()),
            new Starter("Over the top", "Everything turned up. Good for finding the limit, then pulling back.", OverTheTop()),
        };

        /// <summary>Every switch off; the numbers stay at their defaults so turning one layer back on shows it as tuned.</summary>
        static FeelValues Flat()
        {
            var values = new FeelValues();
            foreach (FieldInfo field in typeof(FeelValues).GetFields())
                if (field.FieldType == typeof(bool)) field.SetValue(values, false);
            return values;
        }

        static FeelValues Subtle() => new FeelValues
        {
            mergePop = 0.15f, chestLandSquash = 0.12f, chestOpenStretch = 0.1f, walletPunch = 0.1f, dragScale = 1.06f,
            rattleDegrees = 3f, rattleEveryMs = 1600f,
            shakeOn = false, shakeAmplitude = 0.05f, hitStopOn = false,
            raysIntensity = 0.45f, raysSpeed = 0.03f, raysCount = 10,
            dimAlpha = 0.45f, flashOn = false,
            coinCount = 8, coinSpread = 1f, coinArcHeight = 0.6f, coinStaggerMs = 60f,
            dissolveEdgeWidth = 0.05f,
            sparkleCount = 8, coinBurstCount = 0, dustCount = 4,
            volume = 0.6f, pitchSpread = 0.04f,
            lidLift = 0.12f, lidTilt = 36f, prizeRise = 1.5f,
        };

        static FeelValues OverTheTop() => new FeelValues
        {
            mergePop = 0.6f, chestLandSquash = 0.45f, chestOpenStretch = 0.4f, walletPunch = 0.5f, dragScale = 1.3f,
            rattleDegrees = 13f, rattleEveryMs = 700f,
            shakeAmplitude = 0.38f, shakeFrequency = 34f,
            raysIntensity = 1.5f, raysSpeed = 0.14f, raysCount = 16,
            dimAlpha = 0.75f, flashAlpha = 1f,
            coinCount = 24, coinSpread = 2.4f, coinArcHeight = 2.6f, coinStaggerMs = 30f,
            dissolveEdgeWidth = 0.16f, shineWidth = 0.35f,
            sparkleCount = 48, coinBurstCount = 32, dustCount = 18,
            volume = 1f, pitchSpread = 0.14f,
            lidLift = 0.5f, lidTilt = 78f, prizeRise = 2.1f,
        };
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace JuiceLab
{
    /// <summary>
    /// The feel values the game is using now, in one asset. Code reads <see cref="Values"/> at the moment each effect
    /// plays, so a change applies at once, in Play mode too. Edit it in the Inspector or in Juice Lab ▸ Feel Tuner.
    /// </summary>
    [CreateAssetMenu(menuName = "Juice Lab/Feel Settings", fileName = "FeelSettings")]
    public class FeelSettings : ScriptableObject
    {
        [Tooltip("The preset these values came from. Empty after a value is changed by hand.")]
        [SerializeField] string presetName = "Casual mobile";
        [SerializeField] FeelValues values = new FeelValues();
        [Tooltip("The presets offered in the Feel Tuner.")]
        [SerializeField] List<FeelPreset> presets = new List<FeelPreset>();

        public FeelValues Values => values;
        public string PresetName => presetName;
        public IReadOnlyList<FeelPreset> Presets => presets;

        /// <summary>Takes every value from a preset.</summary>
        public void Apply(FeelPreset preset)
        {
            if (preset == null) return;
            values.CopyFrom(preset.values);
            presetName = preset.name;
        }

        /// <summary>Takes loose values, for example the ones saved before Play started.</summary>
        public void Apply(FeelValues other, string fromPreset)
        {
            values.CopyFrom(other);
            presetName = fromPreset;
        }

        public void SetPresets(IEnumerable<FeelPreset> list)
        {
            presets.Clear();
            presets.AddRange(list);
        }

        public void AddPreset(FeelPreset preset)
        {
            if (preset != null && !presets.Contains(preset)) presets.Add(preset);
        }
    }
}

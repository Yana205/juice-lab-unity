using UnityEditor;
using UnityEngine;

namespace JuiceLab.EditorTools
{
    /// <summary>
    /// The rule of the Feel Tuner: what you change in Play is only kept when you press Save.
    /// Unity keeps changes to a ScriptableObject made during Play, which is easy to do by accident. So when Play
    /// starts, the Feel Settings are remembered here; when Play stops, they are put back. Save moves the memory
    /// forward to the values of that moment, so those are the ones that come back.
    /// </summary>
    [InitializeOnLoad]
    public static class FeelSnapshot
    {
        const string ValuesKey = "JuiceLab.FeelSnapshot.Values";
        const string PresetKey = "JuiceLab.FeelSnapshot.Preset";
        const string PathKey = "JuiceLab.FeelSnapshot.Path";

        static FeelSnapshot() => EditorApplication.playModeStateChanged += OnPlayModeChanged;

        public static bool HasSnapshot => !string.IsNullOrEmpty(SessionState.GetString(ValuesKey, string.Empty));

        /// <summary>The project's Feel Settings asset.</summary>
        public static FeelSettings FindSettings()
        {
            string[] found = AssetDatabase.FindAssets("t:FeelSettings");
            return found.Length == 0 ? null : AssetDatabase.LoadAssetAtPath<FeelSettings>(AssetDatabase.GUIDToAssetPath(found[0]));
        }

        /// <summary>Remembers the settings as they are now.</summary>
        public static void Take(FeelSettings settings)
        {
            if (settings == null) return;
            SessionState.SetString(ValuesKey, JsonUtility.ToJson(settings.Values));
            SessionState.SetString(PresetKey, settings.PresetName ?? string.Empty);
            SessionState.SetString(PathKey, AssetDatabase.GetAssetPath(settings));
        }

        /// <summary>Puts the remembered settings back. Returns false when nothing was remembered.</summary>
        public static bool Restore(FeelSettings settings)
        {
            if (settings == null || !HasSnapshot) return false;
            var remembered = JsonUtility.FromJson<FeelValues>(SessionState.GetString(ValuesKey, string.Empty));
            settings.Apply(remembered, SessionState.GetString(PresetKey, string.Empty));
            EditorUtility.SetDirty(settings);
            return true;
        }

        /// <summary>True when the settings differ from what was remembered: there is something to save or lose.</summary>
        public static bool IsChanged(FeelSettings settings) =>
            settings != null && HasSnapshot && JsonUtility.ToJson(settings.Values) != SessionState.GetString(ValuesKey, string.Empty);

        /// <summary>Keeps the current values: writes the asset and makes them the ones that come back after Play.</summary>
        public static void Save(FeelSettings settings)
        {
            if (settings == null) return;
            Take(settings);
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssetIfDirty(settings);
        }

        public static void Forget() => SessionState.EraseString(ValuesKey);

        static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingEditMode)
            {
                Take(FindSettings());
            }
            else if (change == PlayModeStateChange.EnteredEditMode)
            {
                FeelSettings settings = FindSettings();
                if (Restore(settings)) AssetDatabase.SaveAssetIfDirty(settings);
                Forget();
            }
        }
    }
}

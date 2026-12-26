using System.Collections.Generic;
using System.IO;
using System.Linq;
using JuiceLab.Core;
using UnityEditor;
using UnityEngine;

namespace JuiceLab.EditorTools
{
    /// <summary>
    /// Juice Lab ▸ Feel Tuner: every layer of juice on one panel. Switch layers on and off to see before and after,
    /// pick a preset, drag sliders while the game runs, replay the reward or one step of it, slow time down.
    /// Changes made in Play are only kept when you press Save (see FeelSnapshot).
    /// </summary>
    public class FeelTuner : EditorWindow
    {
        FeelSettings settings;
        SerializedObject serialized;
        Vector2 scroll;
        RewardStepKind step = RewardStepKind.LidOpen;
        string newPresetName = "My preset";
        bool autoTap = true;

        [MenuItem("Juice Lab/Feel Tuner", priority = 0)]
        public static void Open() => GetWindow<FeelTuner>("Feel Tuner").minSize = new Vector2(360f, 480f);

        void OnEnable()
        {
            settings = FeelSnapshot.FindSettings();
            EditorApplication.update += Tick;
        }

        void OnDisable() => EditorApplication.update -= Tick;

        /// <summary>With Auto tap on, opens the chest as soon as it is ready, so Replay shows the whole moment hands-free.</summary>
        void Tick()
        {
            if (!Application.isPlaying) return;
            if (autoTap && Manager != null && Manager.Reward.WaitingForTap) Manager.TapChest();
            Repaint();
        }

        static GameManager Manager => Application.isPlaying ? FindFirstObjectByType<GameManager>() : null;

        void OnGUI()
        {
            settings = (FeelSettings)EditorGUILayout.ObjectField("Feel Settings", settings, typeof(FeelSettings), false);
            if (settings == null)
            {
                EditorGUILayout.HelpBox("No Feel Settings asset found. Run Juice Lab ▸ Rebuild ▸ Everything.", MessageType.Warning);
                return;
            }
            if (serialized == null || serialized.targetObject != settings) serialized = new SerializedObject(settings);
            serialized.Update();

            DrawPresets();
            DrawPlayControls();
            DrawLayers();

            scroll = EditorGUILayout.BeginScrollView(scroll);
            DrawValues();
            EditorGUILayout.EndScrollView();

            if (serialized.ApplyModifiedProperties()) MarkCustom();
            DrawSaveBar();
        }

        void DrawPresets()
        {
            EditorGUILayout.Space(4f);
            List<FeelPreset> presets = settings.Presets.Where(p => p != null).ToList();
            string[] names = presets.Select(p => p.name).Append("(custom)").ToArray();
            int current = presets.FindIndex(p => p.name == settings.PresetName);
            if (current < 0) current = names.Length - 1;

            int picked = EditorGUILayout.Popup(new GUIContent("Preset", "Takes every value from a preset."), current, names);
            if (picked != current && picked < presets.Count)
            {
                Undo.RecordObject(settings, "Apply feel preset");
                settings.Apply(presets[picked]);
                EditorUtility.SetDirty(settings);
                serialized.Update();
            }
            if (current < presets.Count && !string.IsNullOrEmpty(presets[current].note))
                EditorGUILayout.LabelField(presets[current].note, EditorStyles.wordWrappedMiniLabel);
        }

        void DrawPlayControls()
        {
            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField("Play", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(!Application.isPlaying))
            {
                float scale = EditorGUILayout.Slider(new GUIContent("Time scale", "Slow the game down to see a fast moment. 1 is normal speed."),
                    Application.isPlaying ? HitStop.BaseTimeScale : 1f, 0.05f, 2f);
                if (Application.isPlaying && !Mathf.Approximately(scale, HitStop.BaseTimeScale)) HitStop.BaseTimeScale = scale;

                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button(new GUIContent("Replay reward", "Plays the whole reward moment again."), GUILayout.Height(26f)) && Manager != null)
                    {
                        Manager.Reward.Cancel();
                        Manager.ReplayReward();
                    }
                    autoTap = GUILayout.Toggle(autoTap, new GUIContent("Auto tap", "Opens the chest for you as soon as it is ready."), GUILayout.Width(80f));
                }
                using (new EditorGUILayout.HorizontalScope())
                {
                    step = (RewardStepKind)EditorGUILayout.EnumPopup(step);
                    if (GUILayout.Button(new GUIContent("Play single step", "Plays only this step of the Reward Sequence."), GUILayout.Width(130f)) && Manager != null)
                        Manager.Reward.PlayStep(step);
                }
            }
            if (!Application.isPlaying) EditorGUILayout.HelpBox("Press Play to replay the reward and hear the changes. The sliders work in both modes.", MessageType.None);
        }

        /// <summary>One toggle button per layer: every bool in FeelValues whose name ends in "On".</summary>
        void DrawLayers()
        {
            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField("Layers (before and after)", EditorStyles.boldLabel);
            SerializedProperty values = serialized.FindProperty("values");
            var layers = new List<SerializedProperty>();
            foreach (SerializedProperty child in Children(values))
                if (child.propertyType == SerializedPropertyType.Boolean && child.name.EndsWith("On")) layers.Add(child.Copy());

            const int perRow = 3;
            for (int i = 0; i < layers.Count; i += perRow)
            {
                using (new EditorGUILayout.HorizontalScope())
                    for (int j = i; j < Mathf.Min(i + perRow, layers.Count); j++)
                    {
                        string label = ObjectNames.NicifyVariableName(layers[j].name.Substring(0, layers[j].name.Length - 2));
                        layers[j].boolValue = GUILayout.Toggle(layers[j].boolValue, new GUIContent(label, layers[j].tooltip), "Button");
                    }
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("All on")) foreach (SerializedProperty layer in layers) layer.boolValue = true;
                if (GUILayout.Button("All off")) foreach (SerializedProperty layer in layers) layer.boolValue = false;
            }
        }

        /// <summary>Every value, drawn from the fields of FeelValues with their headers, ranges and tooltips.</summary>
        void DrawValues()
        {
            foreach (SerializedProperty child in Children(serialized.FindProperty("values")))
                EditorGUILayout.PropertyField(child, true);
        }

        void DrawSaveBar()
        {
            EditorGUILayout.Space(4f);
            bool playing = Application.isPlaying;
            bool changed = playing && FeelSnapshot.IsChanged(settings);
            if (playing)
                EditorGUILayout.HelpBox(changed
                    ? "Changed in Play. These values go back when Play stops, unless you press Save."
                    : "Changes made in Play are only kept when you press Save.", changed ? MessageType.Warning : MessageType.Info);

            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(playing && !changed))
                    if (GUILayout.Button(new GUIContent("Save", "Keeps these values after Play stops."), GUILayout.Height(24f))) FeelSnapshot.Save(settings);
                using (new EditorGUI.DisabledScope(!changed))
                    if (GUILayout.Button(new GUIContent("Revert", "Goes back to the values from before Play (or the last Save)."), GUILayout.Height(24f)))
                    {
                        FeelSnapshot.Restore(settings);
                        serialized.Update();
                    }
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                newPresetName = EditorGUILayout.TextField(newPresetName);
                if (GUILayout.Button(new GUIContent("Save as new preset", "Makes a new preset asset from these values."), GUILayout.Width(150f)))
                    SaveAsPreset(settings, newPresetName);
            }
        }

        void MarkCustom()
        {
            // A value changed by hand: the settings no longer match the preset they came from.
            FeelPreset from = settings.Presets.FirstOrDefault(p => p != null && p.name == settings.PresetName);
            if (from != null && !from.values.SameAs(settings.Values)) settings.Apply(settings.Values.Clone(), string.Empty);
            EditorUtility.SetDirty(settings);
        }

        /// <summary>Writes the current values to a new preset asset next to the others and adds it to the dropdown.</summary>
        public static FeelPreset SaveAsPreset(FeelSettings settings, string presetName)
        {
            presetName = string.Concat((presetName ?? string.Empty).Split(Path.GetInvalidFileNameChars())).Trim();
            if (settings == null || presetName.Length == 0) return null;

            string folder = SceneBuilder.PresetsFolder;
            Directory.CreateDirectory(folder);
            string path = $"{folder}/{presetName}.asset";
            var preset = AssetDatabase.LoadAssetAtPath<FeelPreset>(path);
            if (preset == null)
            {
                preset = CreateInstance<FeelPreset>();
                preset.values = settings.Values.Clone();
                AssetDatabase.CreateAsset(preset, path);
            }
            else
            {
                preset.values = settings.Values.Clone();
                EditorUtility.SetDirty(preset);
            }
            settings.AddPreset(preset);
            settings.Apply(preset);
            FeelSnapshot.Save(settings); // a new preset is a decision to keep these values
            AssetDatabase.SaveAssets();
            return preset;
        }

        static IEnumerable<SerializedProperty> Children(SerializedProperty parent)
        {
            SerializedProperty child = parent.Copy(), end = parent.GetEndProperty();
            if (!child.NextVisible(true)) yield break;
            while (!SerializedProperty.EqualContents(child, end))
            {
                yield return child;
                if (!child.NextVisible(false)) break;
            }
        }
    }
}

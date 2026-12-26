using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace JuiceLab.EditorTools
{
    /// <summary>
    /// Juice Lab ▸ Sprite Batch: select many textures (or folders) in the Project window, then set their import
    /// settings in one click, or rename them with a pattern. Preview shows what would change without changing it;
    /// Undo last batch puts the last batch back.
    /// </summary>
    public class SpriteBatchWindow : EditorWindow
    {
        [SerializeField] SpriteRecipe recipe = new SpriteRecipe();
        [SerializeField] string pattern = "{name}";
        [SerializeField] int firstNumber = 1;

        SerializedObject serialized;
        List<string> preview = new List<string>();
        string previewTitle = string.Empty;
        Vector2 scroll;

        [MenuItem("Juice Lab/Sprite Batch", priority = 1)]
        public static void Open() => GetWindow<SpriteBatchWindow>("Sprite Batch").minSize = new Vector2(380f, 460f);

        void OnEnable() => serialized = new SerializedObject(this);

        void OnSelectionChange()
        {
            preview.Clear();
            previewTitle = string.Empty;
            Repaint();
        }

        /// <summary>The textures in the selection, including those inside selected folders, in name order.</summary>
        public static List<string> SelectedTextures() =>
            Selection.GetFiltered<Texture2D>(SelectionMode.DeepAssets).Select(AssetDatabase.GetAssetPath)
                .Where(path => path.StartsWith("Assets/")).Distinct().OrderBy(path => path).ToList();

        void OnGUI()
        {
            List<string> paths = SelectedTextures();
            EditorGUILayout.HelpBox(paths.Count == 0
                ? "Select textures or folders in the Project window."
                : $"{paths.Count} texture{(paths.Count == 1 ? "" : "s")} selected.", MessageType.Info);

            serialized.Update();
            EditorGUILayout.LabelField("Import settings", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(serialized.FindProperty("recipe"), true);
            using (new EditorGUI.DisabledScope(paths.Count == 0))
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(new GUIContent("Preview (dry run)", "Lists what would change. Changes nothing.")))
                    Show(SpriteBatch.Preview(paths, recipe), "Import settings that would change");
                if (GUILayout.Button(new GUIContent($"Apply to {paths.Count}", "Writes the settings and reimports the textures that differ.")))
                    Show(new List<string> { $"{SpriteBatch.Apply(paths, recipe)} texture(s) changed." }, "Done");
            }

            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("Rename", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(serialized.FindProperty("pattern"), new GUIContent("Pattern", "{name} is the old name, {n} a running number, {n:00} pads it with zeros."));
            EditorGUILayout.PropertyField(serialized.FindProperty("firstNumber"), new GUIContent("First number"));
            serialized.ApplyModifiedProperties();

            List<RenameStep> plan = SpriteBatch.PlanRename(paths, pattern, firstNumber);
            List<string> problems = SpriteBatch.RenameProblems(plan);
            using (new EditorGUI.DisabledScope(paths.Count == 0))
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(new GUIContent("Preview (dry run)", "Lists the new names. Renames nothing.")))
                    Show(plan.Select(s => $"{s.OldName}  ->  {s.NewName}").Concat(problems.Select(p => "Problem: " + p)).ToList(), "New names");
                using (new EditorGUI.DisabledScope(problems.Count > 0))
                    if (GUILayout.Button(new GUIContent($"Rename {paths.Count}", "Renames the files. References to them keep working.")))
                        Show(new List<string> { $"{SpriteBatch.Rename(plan)} file(s) renamed." }, "Done");
            }
            if (problems.Count > 0 && paths.Count > 0) EditorGUILayout.HelpBox(string.Join("\n", problems), MessageType.Warning);

            EditorGUILayout.Space(8f);
            using (new EditorGUI.DisabledScope(!SpriteBatch.CanUndo))
                if (GUILayout.Button(new GUIContent("Undo last batch", "Puts back the import settings or names from before the last batch.")))
                    Show(new List<string> { $"{SpriteBatch.UndoLast()} file(s) put back." }, "Undone");

            if (preview.Count == 0 && previewTitle.Length == 0) return;
            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField(previewTitle, EditorStyles.boldLabel);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            if (preview.Count == 0) EditorGUILayout.LabelField("Nothing would change.", EditorStyles.miniLabel);
            foreach (string line in preview) EditorGUILayout.LabelField(line, EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.EndScrollView();
        }

        void Show(List<string> lines, string title)
        {
            preview = lines;
            previewTitle = title;
        }
    }
}

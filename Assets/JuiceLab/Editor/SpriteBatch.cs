using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace JuiceLab.EditorTools
{
    /// <summary>The import settings the Sprite Batch tool writes to every selected texture.</summary>
    [Serializable]
    public class SpriteRecipe
    {
        [Tooltip("Import as a single sprite.")]
        public bool singleSprite = true;
        [Tooltip("Pixels that make one world unit.")]
        [Min(1)] public int pixelsPerUnit = 128;
        [Tooltip("Longest side after import. Pick the smallest that still looks sharp on a phone.")]
        public int maxSize = 512;
        [Tooltip("Mipmaps are smaller copies for far-away 3D objects. A 2D game never needs them: off saves a third of the memory.")]
        public bool mipmaps;
        public FilterMode filter = FilterMode.Bilinear;
        public TextureImporterCompression compression = TextureImporterCompression.Compressed;
        [Tooltip("Android: ASTC is what every phone GPU from the last years reads directly.")]
        public bool androidOverride = true;
        public TextureImporterFormat androidFormat = TextureImporterFormat.ASTC_6x6;
        [Tooltip("WebGL: ASTC for a web build that targets phones.")]
        public bool webOverride = true;
        public TextureImporterFormat webFormat = TextureImporterFormat.ASTC_6x6;
    }

    /// <summary>One file's new name in a batch rename.</summary>
    public readonly struct RenameStep
    {
        public readonly string Path;
        public readonly string NewName;

        public RenameStep(string path, string newName)
        {
            Path = path;
            NewName = newName;
        }

        public string OldName => System.IO.Path.GetFileNameWithoutExtension(Path);
    }

    /// <summary>
    /// The work behind the Sprite Batch window, as plain functions: say what would change (the dry run), change it,
    /// and put it back. The window only draws; the tests call these directly.
    /// </summary>
    public static class SpriteBatch
    {
        static readonly string[] Platforms = { "Android", "WebGL" };

        /// <summary>The dry run: one line per texture that would change, saying what changes. Changes nothing.</summary>
        public static List<string> Preview(IEnumerable<string> paths, SpriteRecipe recipe)
        {
            var lines = new List<string>();
            foreach (string path in paths)
            {
                if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) continue;
                List<string> changes = Differences(importer, recipe);
                if (changes.Count > 0) lines.Add($"{Path.GetFileName(path)}: {string.Join(", ", changes)}");
            }
            return lines;
        }

        /// <summary>
        /// Writes the recipe to every texture that differs from it and reimports those. Returns how many changed.
        /// The settings from before are kept, so <see cref="UndoLast"/> can put them back.
        /// </summary>
        public static int Apply(IEnumerable<string> paths, SpriteRecipe recipe)
        {
            var before = new UndoRecord();
            int changed = 0;
            try
            {
                AssetDatabase.StartAssetEditing();
                foreach (string path in paths)
                {
                    if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) continue;
                    if (Differences(importer, recipe).Count == 0) continue;
                    before.paths.Add(path);
                    before.settings.Add(JsonUtility.ToJson(ImportState.Of(importer)));
                    Write(importer, recipe);
                    importer.SaveAndReimport();
                    changed++;
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            if (changed > 0) Remember(before);
            return changed;
        }

        /// <summary>
        /// New names from a pattern. {name} is the old name, {n} a running number; {n:000} pads it with zeros.
        /// Example: "coin_{n:00}" gives coin_01, coin_02.
        /// </summary>
        public static List<RenameStep> PlanRename(IList<string> paths, string pattern, int firstNumber)
        {
            var plan = new List<RenameStep>();
            for (int i = 0; i < paths.Count; i++)
            {
                string old = Path.GetFileNameWithoutExtension(paths[i]);
                plan.Add(new RenameStep(paths[i], Fill(pattern ?? string.Empty, old, firstNumber + i)));
            }
            return plan;
        }

        /// <summary>Why a rename cannot run, in words. Empty when it can.</summary>
        public static List<string> RenameProblems(IList<RenameStep> plan)
        {
            var problems = new List<string>();
            char[] invalid = Path.GetInvalidFileNameChars();
            foreach (RenameStep step in plan)
            {
                if (string.IsNullOrWhiteSpace(step.NewName)) problems.Add($"{step.OldName} would get an empty name.");
                else if (step.NewName.IndexOfAny(invalid) >= 0 || step.NewName.Contains("/")) problems.Add($"\"{step.NewName}\" has a character a file name cannot have.");
            }
            foreach (var same in plan.GroupBy(s => Path.GetDirectoryName(s.Path) + "/" + s.NewName).Where(g => g.Count() > 1))
                problems.Add($"{same.Count()} files would be called {Path.GetFileName(same.Key)}. Add {{n}} to the pattern.");

            var moving = new HashSet<string>(plan.Select(s => s.Path));
            foreach (RenameStep step in plan)
            {
                string target = Path.GetDirectoryName(step.Path).Replace('\\', '/') + "/" + step.NewName + Path.GetExtension(step.Path);
                if (target != step.Path && !moving.Contains(target) && File.Exists(target))
                    problems.Add($"{Path.GetFileName(target)} already exists.");
            }
            return problems;
        }

        /// <summary>Renames the files. Returns how many were renamed. <see cref="UndoLast"/> gives the old names back.</summary>
        public static int Rename(IList<RenameStep> plan)
        {
            if (RenameProblems(plan).Count > 0) return 0;
            var before = new UndoRecord();
            int renamed = 0;
            foreach (RenameStep step in plan)
            {
                if (step.NewName == step.OldName) continue;
                string guid = AssetDatabase.AssetPathToGUID(step.Path);
                string error = AssetDatabase.RenameAsset(step.Path, step.NewName);
                if (!string.IsNullOrEmpty(error))
                {
                    Debug.LogWarning($"Sprite Batch: {step.OldName} was not renamed. {error}");
                    continue;
                }
                before.renamedGuids.Add(guid);
                before.oldNames.Add(step.OldName);
                renamed++;
            }
            if (renamed > 0) Remember(before);
            AssetDatabase.SaveAssets();
            return renamed;
        }

        /// <summary>True when there is a batch to put back.</summary>
        public static bool CanUndo => !string.IsNullOrEmpty(SessionState.GetString(UndoKey, string.Empty));

        /// <summary>
        /// Puts back the last batch: the old import settings or the old names. Import settings and file names live
        /// outside Unity's Ctrl+Z, so the tool keeps its own record of the last batch. Returns how many files it restored.
        /// </summary>
        public static int UndoLast()
        {
            string json = SessionState.GetString(UndoKey, string.Empty);
            if (string.IsNullOrEmpty(json)) return 0;
            var record = JsonUtility.FromJson<UndoRecord>(json);
            SessionState.EraseString(UndoKey);

            int restored = 0;
            for (int i = 0; i < record.paths.Count; i++)
            {
                if (!(AssetImporter.GetAtPath(record.paths[i]) is TextureImporter importer)) continue;
                JsonUtility.FromJson<ImportState>(record.settings[i]).WriteTo(importer);
                importer.SaveAndReimport();
                restored++;
            }
            for (int i = 0; i < record.renamedGuids.Count; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(record.renamedGuids[i]);
                if (string.IsNullOrEmpty(path)) continue;
                if (string.IsNullOrEmpty(AssetDatabase.RenameAsset(path, record.oldNames[i]))) restored++;
            }
            AssetDatabase.SaveAssets();
            return restored;
        }

        const string UndoKey = "JuiceLab.SpriteBatch.Undo";

        [Serializable]
        class UndoRecord
        {
            public List<string> paths = new List<string>();
            public List<string> settings = new List<string>();
            public List<string> renamedGuids = new List<string>();
            public List<string> oldNames = new List<string>();
        }

        /// <summary>The import settings the tool touches, as they were before a batch.</summary>
        [Serializable]
        class ImportState
        {
            public TextureImporterType type;
            public SpriteImportMode spriteMode;
            public float pixelsPerUnit;
            public int maxSize;
            public bool mipmaps, alphaIsTransparency;
            public FilterMode filter;
            public TextureImporterCompression compression;
            public bool[] overridden = new bool[Platforms.Length];
            public TextureImporterFormat[] format = new TextureImporterFormat[Platforms.Length];
            public int[] platformMaxSize = new int[Platforms.Length];

            public static ImportState Of(TextureImporter importer)
            {
                var state = new ImportState
                {
                    type = importer.textureType, spriteMode = importer.spriteImportMode, pixelsPerUnit = importer.spritePixelsPerUnit,
                    maxSize = importer.maxTextureSize, mipmaps = importer.mipmapEnabled, alphaIsTransparency = importer.alphaIsTransparency,
                    filter = importer.filterMode, compression = importer.textureCompression,
                };
                for (int i = 0; i < Platforms.Length; i++)
                {
                    TextureImporterPlatformSettings settings = importer.GetPlatformTextureSettings(Platforms[i]);
                    state.overridden[i] = settings.overridden;
                    state.format[i] = settings.format;
                    state.platformMaxSize[i] = settings.maxTextureSize;
                }
                return state;
            }

            public void WriteTo(TextureImporter importer)
            {
                importer.textureType = type;
                if (type == TextureImporterType.Sprite) importer.spriteImportMode = spriteMode;
                importer.spritePixelsPerUnit = pixelsPerUnit;
                importer.maxTextureSize = maxSize;
                importer.mipmapEnabled = mipmaps;
                importer.alphaIsTransparency = alphaIsTransparency;
                importer.filterMode = filter;
                importer.textureCompression = compression;
                for (int i = 0; i < Platforms.Length; i++)
                {
                    TextureImporterPlatformSettings settings = importer.GetPlatformTextureSettings(Platforms[i]);
                    settings.overridden = overridden[i];
                    settings.format = format[i];
                    settings.maxTextureSize = platformMaxSize[i];
                    importer.SetPlatformTextureSettings(settings);
                }
            }
        }

        static void Remember(UndoRecord record) => SessionState.SetString(UndoKey, JsonUtility.ToJson(record));

        static string Fill(string pattern, string oldName, int number)
        {
            string result = pattern.Replace("{name}", oldName);
            int at;
            while ((at = result.IndexOf("{n", StringComparison.Ordinal)) >= 0)
            {
                int end = result.IndexOf('}', at);
                if (end < 0) break;
                string inside = result.Substring(at + 2, end - at - 2); // "" or ":000"
                string digits = inside.StartsWith(":") ? number.ToString(new string('0', Mathf.Max(1, inside.Length - 1))) : number.ToString();
                result = result.Substring(0, at) + digits + result.Substring(end + 1);
            }
            return result.Trim();
        }

        static List<string> Differences(TextureImporter importer, SpriteRecipe recipe)
        {
            var changes = new List<string>();
            if (recipe.singleSprite)
            {
                if (importer.textureType != TextureImporterType.Sprite) changes.Add($"type {importer.textureType} -> Sprite");
                else if (importer.spriteImportMode != SpriteImportMode.Single) changes.Add($"sprite mode {importer.spriteImportMode} -> Single");
            }
            if (!Mathf.Approximately(importer.spritePixelsPerUnit, recipe.pixelsPerUnit)) changes.Add($"pixels per unit {importer.spritePixelsPerUnit} -> {recipe.pixelsPerUnit}");
            if (importer.maxTextureSize != recipe.maxSize) changes.Add($"max size {importer.maxTextureSize} -> {recipe.maxSize}");
            if (importer.mipmapEnabled != recipe.mipmaps) changes.Add($"mipmaps {OnOff(importer.mipmapEnabled)} -> {OnOff(recipe.mipmaps)}");
            if (importer.filterMode != recipe.filter) changes.Add($"filter {importer.filterMode} -> {recipe.filter}");
            if (importer.textureCompression != recipe.compression) changes.Add($"compression {importer.textureCompression} -> {recipe.compression}");
            Compare(importer, "Android", recipe.androidOverride, recipe.androidFormat, recipe.maxSize, changes);
            Compare(importer, "WebGL", recipe.webOverride, recipe.webFormat, recipe.maxSize, changes);
            return changes;
        }

        static void Compare(TextureImporter importer, string platform, bool wanted, TextureImporterFormat format, int maxSize, List<string> changes)
        {
            TextureImporterPlatformSettings now = importer.GetPlatformTextureSettings(platform);
            if (now.overridden != wanted) changes.Add($"{platform} override {OnOff(now.overridden)} -> {OnOff(wanted)}");
            else if (wanted && (now.format != format || now.maxTextureSize != maxSize)) changes.Add($"{platform} {now.format} {now.maxTextureSize} -> {format} {maxSize}");
        }

        static void Write(TextureImporter importer, SpriteRecipe recipe)
        {
            if (recipe.singleSprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
            }
            importer.spritePixelsPerUnit = recipe.pixelsPerUnit;
            importer.maxTextureSize = recipe.maxSize;
            importer.mipmapEnabled = recipe.mipmaps;
            importer.filterMode = recipe.filter;
            importer.textureCompression = recipe.compression;
            for (int i = 0; i < Platforms.Length; i++)
            {
                bool wanted = i == 0 ? recipe.androidOverride : recipe.webOverride;
                TextureImporterPlatformSettings settings = importer.GetPlatformTextureSettings(Platforms[i]);
                settings.overridden = wanted;
                if (wanted)
                {
                    settings.format = i == 0 ? recipe.androidFormat : recipe.webFormat;
                    settings.maxTextureSize = recipe.maxSize;
                }
                importer.SetPlatformTextureSettings(settings);
            }
        }

        static string OnOff(bool on) => on ? "on" : "off";
    }
}

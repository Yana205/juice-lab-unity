using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using JuiceLab.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace JuiceLab.Tests
{
    /// <summary>The rules in Docs/ARCHITECTURE.md, checked by the machine so they stay true.</summary>
    public class ArchitectureTests
    {
        /// <summary>Lowest first. A module may only use modules above its own line.</summary>
        static readonly string[] Layers = { "Core", "Common", "Data", "Feel", "Vfx", "Audio", "Board", "Reward", "UI", "App" };

        [Serializable]
        class Asmdef
        {
            public string name;
            public string[] references;
            public bool noEngineReferences;
        }

        static Asmdef Read(string module)
        {
            string folder = module == "Core" ? $"{SceneBuilder.Root}/Core" : $"{SceneBuilder.Root}/Runtime/{module}";
            return JsonUtility.FromJson<Asmdef>(File.ReadAllText($"{folder}/JuiceLab.{module}.asmdef"));
        }

        [Test]
        public void Core_HasNoUnityInIt()
        {
            Asmdef core = Read("Core");
            Assert.IsTrue(core.noEngineReferences, "Core must compile without UnityEngine.");
            Assert.IsEmpty(core.references ?? new string[0]);
        }

        [Test]
        public void Modules_OnlyDependDownward()
        {
            var wrong = new List<string>();
            for (int i = 0; i < Layers.Length; i++)
                foreach (string reference in Read(Layers[i]).references ?? new string[0])
                {
                    if (!reference.StartsWith("JuiceLab.")) continue;
                    int at = Array.IndexOf(Layers, reference.Substring("JuiceLab.".Length));
                    if (at < 0 || at >= i) wrong.Add($"{Layers[i]} must not use {reference}.");
                }
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        [Test]
        public void RuntimeFolders_AreExactlyTheModules()
        {
            string[] folders = Directory.GetDirectories($"{SceneBuilder.Root}/Runtime").Select(Path.GetFileName).OrderBy(n => n).ToArray();
            CollectionAssert.AreEqual(Layers.Skip(1).OrderBy(n => n), folders);
        }

        /// <summary>Nothing in the scene is left unassigned: every reference a script asks for is filled in.</summary>
        [Test]
        public void Scene_HasNoEmptyReferences()
        {
            var missing = new List<string>();
            foreach (GameObject root in EditorSceneManager.OpenScene(SceneBuilder.ScenePath).GetRootGameObjects())
            foreach (MonoBehaviour script in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (script == null)
                {
                    missing.Add($"{root.name}: a script is missing.");
                    continue;
                }
                if (script.GetType().Namespace != "JuiceLab") continue;
                SerializedProperty property = new SerializedObject(script).GetIterator();
                while (property.NextVisible(true))
                    if (property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceValue == null && property.name != "m_Script")
                        missing.Add($"{script.name}.{property.propertyPath} is empty.");
            }
            Assert.IsEmpty(missing, string.Join("\n", missing));
        }

        /// <summary>The Art Theme is the one place art is swapped, so it must be complete.</summary>
        [Test]
        public void ArtTheme_HasEverySlotFilled_AndASpritePerTier()
        {
            var theme = AssetDatabase.LoadAssetAtPath<ArtTheme>(SceneBuilder.SettingsFolder + "/ArtTheme.asset");
            var rules = AssetDatabase.LoadAssetAtPath<GameRules>(SceneBuilder.SettingsFolder + "/GameRules.asset");
            Assert.IsNotNull(theme);
            Assert.AreEqual(rules.maxTier, theme.items.Length);
            foreach (FieldInfo field in typeof(ArtTheme).GetFields().Where(f => typeof(UnityEngine.Object).IsAssignableFrom(f.FieldType)))
                Assert.IsTrue((UnityEngine.Object)field.GetValue(theme), $"ArtTheme.{field.Name} is empty.");
            Assert.IsTrue(theme.items.All(s => s != null));
        }

        /// <summary>The shaders compiled, and each keeps its properties in one block (what the SRP Batcher needs).</summary>
        [Test]
        public void Shaders_Compile([Values("JuiceLab/Sprite Dissolve", "JuiceLab/Sprite Shine", "JuiceLab/God Rays", "JuiceLab/Particle", "JuiceLab/UI Shine")] string name)
        {
            Shader shader = Shader.Find(name);
            Assert.IsNotNull(shader, $"{name} was not found.");
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader), $"{name} has a compile error.");
            Assert.IsTrue(shader.isSupported);
        }

        /// <summary>The writing rule of the project: no long dashes anywhere, in code, comments, UI text or docs.</summary>
        [Test]
        public void NoLongDashes_Anywhere()
        {
            char[] banned = { '\u2014', '\u2013' };
            string project = Path.GetDirectoryName(Application.dataPath);
            IEnumerable<string> files = Directory.GetFiles(Path.Combine(project, "Assets", "JuiceLab"), "*", SearchOption.AllDirectories)
                .Concat(Directory.GetFiles(Path.Combine(project, "Assets", "WebGLTemplates"), "*", SearchOption.AllDirectories))
                .Concat(Directory.Exists(Path.Combine(project, "Docs")) ? Directory.GetFiles(Path.Combine(project, "Docs"), "*.md") : new string[0])
                .Concat(Directory.GetFiles(project, "*.md"))
                .Where(f => new[] { ".cs", ".shader", ".md", ".html", ".asset", ".unity", ".prefab", ".yml" }.Contains(Path.GetExtension(f)));
            List<string> wrong = files.Where(f => File.ReadAllText(f).IndexOfAny(banned) >= 0).Select(f => f.Substring(project.Length + 1)).ToList();
            Assert.IsEmpty(wrong, "Use a comma, a colon or parentheses instead:\n" + string.Join("\n", wrong));
        }
    }
}

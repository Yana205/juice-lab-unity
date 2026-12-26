using System.Collections.Generic;
using System.IO;
using System.Linq;
using JuiceLab.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace JuiceLab.Tests
{
    /// <summary>The performance budget: the project is inside it, and the check really does fail on what is too heavy.</summary>
    public class BudgetTests
    {
        const string Folder = "Assets/__BudgetTest";

        [TearDown]
        public void Clean() => AssetDatabase.DeleteAsset(Folder);

        [Test]
        public void TheProject_IsInsideItsBudget()
        {
            List<string> problems = BudgetCheck.Problems();
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [Test]
        public void TheParticlePrefabs_Together_FitTheCap()
        {
            PerfBudget budget = BudgetCheck.FindBudget();
            int together = AssetDatabase.FindAssets("t:Prefab", new[] { SceneBuilder.VfxFolder }).Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<GameObject>).Sum(p => p.GetComponent<ParticleSystem>().main.maxParticles);
            Assert.Greater(together, 0);
            Assert.LessOrEqual(together, budget.maxParticlesAlive);
        }

        [Test]
        public void APrefabWithTooManyParticles_Fails()
        {
            var budget = ScriptableObject.CreateInstance<PerfBudget>();
            budget.maxParticlesPerPrefab = 64;
            budget.maxParticlesAlive = 160;
            var heavy = new GameObject("HeavyBurst", typeof(ParticleSystem));
            ParticleSystem.MainModule main = heavy.GetComponent<ParticleSystem>().main;
            main.maxParticles = 1000;
            main.loop = false;
            try
            {
                List<string> problems = BudgetCheck.PrefabProblems(new[] { heavy }, budget);
                Assert.IsTrue(problems.Any(p => p.Contains("HeavyBurst") && p.Contains("1000")), string.Join("\n", problems));
                Assert.IsTrue(problems.Any(p => p.Contains("All effects together")), string.Join("\n", problems));
            }
            finally
            {
                Object.DestroyImmediate(heavy);
                Object.DestroyImmediate(budget);
            }
        }

        [Test]
        public void ALoopingEmitter_Fails()
        {
            var budget = ScriptableObject.CreateInstance<PerfBudget>();
            var looping = new GameObject("EndlessSmoke", typeof(ParticleSystem));
            ParticleSystem system = looping.GetComponent<ParticleSystem>();
            ParticleSystem.MainModule main = system.main;
            main.maxParticles = 10;
            main.loop = true;
            try
            {
                List<string> problems = BudgetCheck.PrefabProblems(new[] { looping }, budget);
                Assert.IsTrue(problems.Any(p => p.Contains("EndlessSmoke") && p.Contains("loops")), string.Join("\n", problems));
            }
            finally
            {
                Object.DestroyImmediate(looping);
                Object.DestroyImmediate(budget);
            }
        }

        [Test]
        public void ATextureLargerThanTheBudget_OrWithMipmaps_Fails()
        {
            var budget = ScriptableObject.CreateInstance<PerfBudget>();
            budget.maxTextureSize = 512;
            Directory.CreateDirectory(Folder);
            string path = Folder + "/huge.png";
            var texture = new Texture2D(1024, 64);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.maxTextureSize = 2048;
            importer.mipmapEnabled = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();

            List<string> problems = BudgetCheck.TextureProblems(path, budget);
            Assert.IsTrue(problems.Any(p => p.Contains("1024 x 64")), string.Join("\n", problems));
            Assert.IsTrue(problems.Any(p => p.Contains("mipmaps are on")), string.Join("\n", problems));
            Object.DestroyImmediate(budget);
        }
    }
}

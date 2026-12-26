using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace JuiceLab.EditorTools
{
    /// <summary>
    /// Juice Lab ▸ Budget Check: reads the PerfBudget asset and fails when a particle prefab can hold more particles
    /// than allowed, when all effects together could pass the cap, or when a texture is larger than allowed or has
    /// mipmaps. The same check runs as a test, so a too-heavy asset never gets merged.
    /// </summary>
    public static class BudgetCheck
    {
        static readonly string[] PrefabFolders = { SceneBuilder.PrefabsFolder };
        static readonly string[] TextureFolders = { SceneBuilder.Root + "/Art" };

        [MenuItem("Juice Lab/Budget Check", priority = 2)]
        public static void RunFromMenu()
        {
            List<string> problems = Problems();
            if (problems.Count == 0)
            {
                Debug.Log("Budget Check: everything is inside the budget.");
                EditorUtility.DisplayDialog("Budget Check", "Everything is inside the budget.", "OK");
                return;
            }
            foreach (string problem in problems) Debug.LogError("Budget Check: " + problem);
            EditorUtility.DisplayDialog("Budget Check", $"{problems.Count} problem(s):\n\n{string.Join("\n", problems)}", "OK");
        }

        /// <summary>Batch mode: exits with code 1 when something is over budget.</summary>
        public static void RunFromCommandLine()
        {
            List<string> problems = Problems();
            foreach (string problem in problems) Debug.LogError("Budget Check: " + problem);
            if (problems.Count == 0) Debug.Log("Budget Check: everything is inside the budget.");
            EditorApplication.Exit(problems.Count == 0 ? 0 : 1);
        }

        public static PerfBudget FindBudget()
        {
            string[] found = AssetDatabase.FindAssets("t:PerfBudget");
            return found.Length == 0 ? null : AssetDatabase.LoadAssetAtPath<PerfBudget>(AssetDatabase.GUIDToAssetPath(found[0]));
        }

        /// <summary>Everything over budget in the project's prefabs and art, in words. Empty when all is fine.</summary>
        public static List<string> Problems()
        {
            PerfBudget budget = FindBudget();
            if (budget == null) return new List<string> { "There is no PerfBudget asset." };

            var problems = new List<string>();
            var prefabs = AssetDatabase.FindAssets("t:Prefab", PrefabFolders).Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<GameObject>).Where(p => p != null).ToList();
            problems.AddRange(PrefabProblems(prefabs, budget));

            foreach (string path in AssetDatabase.FindAssets("t:Texture2D", TextureFolders).Select(AssetDatabase.GUIDToAssetPath))
                problems.AddRange(TextureProblems(path, budget));
            return problems;
        }

        /// <summary>The particle rules, for a given set of prefabs.</summary>
        public static List<string> PrefabProblems(IEnumerable<GameObject> prefabs, PerfBudget budget)
        {
            var problems = new List<string>();
            int together = 0;
            foreach (GameObject prefab in prefabs)
            foreach (ParticleSystem system in prefab.GetComponentsInChildren<ParticleSystem>(true))
            {
                int max = system.main.maxParticles;
                together += max;
                if (max > budget.maxParticlesPerPrefab)
                    problems.Add($"{prefab.name}: Max Particles is {max}, the budget for one effect is {budget.maxParticlesPerPrefab}.");
                if (system.main.loop && system.emission.enabled && system.emission.rateOverTime.constantMax > 0f)
                    problems.Add($"{prefab.name}: it loops and emits by itself. Effects here are bursts asked for by the Particles script.");
            }
            if (together > budget.maxParticlesAlive)
                problems.Add($"All effects together can hold {together} particles, the budget is {budget.maxParticlesAlive} alive at once.");
            return problems;
        }

        /// <summary>The texture rules, for one texture.</summary>
        public static List<string> TextureProblems(string path, PerfBudget budget)
        {
            var problems = new List<string>();
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null) return problems;
            string name = System.IO.Path.GetFileName(path);
            if (Mathf.Max(texture.width, texture.height) > budget.maxTextureSize)
                problems.Add($"{name}: {texture.width} x {texture.height} is larger than the budget of {budget.maxTextureSize}. Lower Max Size (Juice Lab ▸ Sprite Batch).");
            if (AssetImporter.GetAtPath(path) is TextureImporter importer && importer.mipmapEnabled)
                problems.Add($"{name}: mipmaps are on. A 2D game does not need them; they cost a third more memory.");
            return problems;
        }
    }
}

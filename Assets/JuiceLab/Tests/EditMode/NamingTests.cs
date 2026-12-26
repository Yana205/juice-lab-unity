using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using JuiceLab.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace JuiceLab.Tests
{
    /// <summary>
    /// The Hierarchy's naming system (README, "Names"): a name says what it is about, then what kind of thing it is.
    /// A subject word means one thing, so everything that shares it sits under the object that carries it.
    /// The same rules as in Match Hatch, so someone who knows one project can find their way in the other.
    /// </summary>
    public class NamingTests
    {
        /// <summary>What kind of thing it is: the only words that repeat across subjects.</summary>
        static readonly string[] Kinds =
        {
            "Canvas", "Art", "Picture", "Sign", "Card", "Safe", "Area", "Bar", "Button", "Slider",
            "Text", "Title", "Caption", "Number", "Icon", "Input", "Manager",
            "Top", "Middle", "Bottom", "Left", "Right",
        };

        static readonly string[] Sections = { "--- LOGIC ---", "--- CAMERA ---", "--- SCREEN ---" };

        /// <summary>Unity makes these in every scene, and every Unity developer knows them by these names.</summary>
        static readonly string[] UnityOwn = { "Main Camera", "Global Light 2D", "EventSystem" };

        [Test]
        public void Scene_NamesFollowTheSystem()
        {
            GameObject[] roots = EditorSceneManager.OpenScene(SceneBuilder.ScenePath).GetRootGameObjects();
            CollectionAssert.AreEqual(Sections, roots.Select(r => r.name), "The three sections, in this order.");
            AssertNone(Wrong(roots.SelectMany(r => Own(r.transform)).ToArray()));
        }

        [Test]
        public void Prefab_NamesFollowTheSystem()
        {
            string[] paths = AssetDatabase.FindAssets("t:Prefab", new[] { SceneBuilder.PrefabsFolder }).Select(AssetDatabase.GUIDToAssetPath).ToArray();
            Assert.That(paths.Length, Is.GreaterThanOrEqualTo(6));
            AssertNone(paths.SelectMany(path => Wrong(Own(AssetDatabase.LoadAssetAtPath<GameObject>(path).transform).ToArray())).ToList());
        }

        /// <summary>What runs the scene is found by one name, in the Hierarchy and on its script.</summary>
        [Test]
        public void Logic_ObjectsAndTheirScripts_ShareAName()
        {
            Transform logic = EditorSceneManager.OpenScene(SceneBuilder.ScenePath).GetRootGameObjects()[0].transform;
            MonoBehaviour[] scripts = logic.GetComponentsInChildren<MonoBehaviour>(true).Where(s => s.GetType().Namespace == "JuiceLab").ToArray();
            Assert.That(scripts.Length, Is.GreaterThanOrEqualTo(6));
            AssertNone(scripts.Where(s => s.name != s.GetType().Name).Select(s => $"{PathOf(s.transform)} carries the script {s.GetType().Name}").ToList());
        }

        /// <summary>On the screen, a sign or button and the script that drives it share a name too.</summary>
        [Test]
        public void Screen_SignsAndButtons_ShareANameWithTheirScript()
        {
            Transform screen = EditorSceneManager.OpenScene(SceneBuilder.ScenePath).GetRootGameObjects()[2].transform;
            MonoBehaviour[] scripts = screen.GetComponentsInChildren<MonoBehaviour>(true)
                .Where(s => s.GetType().Namespace == "JuiceLab" && (s.GetType().Name.EndsWith("Sign") || s.GetType().Name.EndsWith("Button"))).ToArray();
            Assert.That(scripts.Length, Is.GreaterThanOrEqualTo(5));
            AssertNone(scripts.Where(s => s.name != s.GetType().Name).Select(s => $"{PathOf(s.transform)} carries the script {s.GetType().Name}").ToList());
        }

        static void AssertNone(List<string> wrong) => Assert.IsEmpty(wrong, string.Join("\n", wrong));

        static List<string> Wrong(Transform[] all)
        {
            var wrong = new List<string>();
            foreach (Transform t in all)
                if (!Sections.Contains(t.name) && !UnityOwn.Contains(t.name) && !Regex.IsMatch(t.name, "^([A-Z][a-z]+[0-9]*)+$"))
                    wrong.Add($"{PathOf(t)}: write it as words in capitals without spaces, like CoinsNumber");

            foreach (var same in all.GroupBy(t => t.name).Where(g => g.Count() > 1))
                wrong.Add($"{same.Count()} objects are called {same.Key}: {string.Join(", ", same.Select(PathOf))}");

            foreach (string word in all.SelectMany(Subjects).Distinct())
            {
                // The highest objects with the word. More than one means the word stands for two things.
                Transform[] tops = all.Where(t => Subjects(t).Contains(word) && !Ancestors(t).Any(a => Subjects(a).Contains(word))).ToArray();
                if (tops.Length > 1) wrong.Add($"\"{word}\" means {tops.Length} things: {string.Join(", ", tops.Select(PathOf))}");
            }
            return wrong;
        }

        /// <summary>The objects named here. The parts inside a nested prefab are named in that prefab.</summary>
        static IEnumerable<Transform> Own(Transform root) => root.GetComponentsInChildren<Transform>(true)
            .Where(t => (t.gameObject.hideFlags & HideFlags.DontSave) == 0)
            .Where(t => t == root || !Ancestors(t).TakeWhile(a => a != root).Any(a => PrefabUtility.IsAnyPrefabInstanceRoot(a.gameObject)));

        static IEnumerable<string> Subjects(Transform t) => UnityOwn.Contains(t.name) || Sections.Contains(t.name)
            ? Enumerable.Empty<string>()
            : Regex.Matches(t.name, "[A-Z][a-z]+|[A-Z]+").Cast<Match>().Select(m => Singular(m.Value)).Except(Kinds);

        static string Singular(string word)
        {
            word = char.ToUpperInvariant(word[0]) + word.Substring(1).ToLowerInvariant();
            return word == "Canvas" ? word : word.TrimEnd('s');
        }

        static IEnumerable<Transform> Ancestors(Transform t)
        {
            for (Transform a = t.parent; a != null; a = a.parent) yield return a;
        }

        static string PathOf(Transform t) => string.Join("/", Ancestors(t).Reverse().Append(t).Select(a => a.name));
    }
}

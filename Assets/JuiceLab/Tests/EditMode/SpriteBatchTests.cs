using System.Collections.Generic;
using System.IO;
using System.Linq;
using JuiceLab.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace JuiceLab.Tests
{
    /// <summary>The Sprite Batch tool: a dry run changes nothing, Apply changes what the dry run said, Undo puts it back.</summary>
    public class SpriteBatchTests
    {
        const string Folder = "Assets/__SpriteBatchTest";
        List<string> paths;

        [SetUp]
        public void MakeTextures()
        {
            Directory.CreateDirectory(Folder);
            paths = new List<string>();
            foreach (string name in new[] { "IMG_0041", "IMG_0042", "final_FINAL2" })
            {
                string path = $"{Folder}/{name}.png";
                var texture = new Texture2D(32, 32);
                File.WriteAllBytes(path, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                paths.Add(path);
            }
            AssetDatabase.Refresh();
            // Start from what Unity gives a dropped-in picture in a 3D-minded project: a plain texture with mipmaps.
            foreach (string path in paths)
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Default;
                importer.mipmapEnabled = true;
                importer.maxTextureSize = 2048;
                importer.SaveAndReimport();
            }
        }

        [TearDown]
        public void Clean()
        {
            SpriteBatch.UndoLast(); // drop any record a test left behind
            AssetDatabase.DeleteAsset(Folder);
        }

        [Test]
        public void Preview_SaysWhatWouldChange_AndChangesNothing()
        {
            List<string> lines = SpriteBatch.Preview(paths, new SpriteRecipe());

            Assert.AreEqual(3, lines.Count);
            StringAssert.Contains("type Default -> Sprite", lines[0]);
            StringAssert.Contains("mipmaps on -> off", lines[0]);
            StringAssert.Contains("max size 2048 -> 512", lines[0]);
            StringAssert.Contains("Android override off -> on", lines[0]);
            var importer = (TextureImporter)AssetImporter.GetAtPath(paths[0]);
            Assert.AreEqual(TextureImporterType.Default, importer.textureType);
            Assert.IsTrue(importer.mipmapEnabled);
        }

        [Test]
        public void Apply_WritesTheRecipe_ThenThereIsNothingLeftToChange()
        {
            var recipe = new SpriteRecipe { pixelsPerUnit = 64, maxSize = 256 };

            Assert.AreEqual(3, SpriteBatch.Apply(paths, recipe));

            foreach (string path in paths)
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                Assert.AreEqual(TextureImporterType.Sprite, importer.textureType);
                Assert.AreEqual(SpriteImportMode.Single, importer.spriteImportMode);
                Assert.AreEqual(64f, importer.spritePixelsPerUnit);
                Assert.AreEqual(256, importer.maxTextureSize);
                Assert.IsFalse(importer.mipmapEnabled);
                TextureImporterPlatformSettings android = importer.GetPlatformTextureSettings("Android");
                Assert.IsTrue(android.overridden);
                Assert.AreEqual(TextureImporterFormat.ASTC_6x6, android.format);
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Sprite>(path), "The texture is a sprite now.");
            }
            Assert.IsEmpty(SpriteBatch.Preview(paths, recipe));
            Assert.AreEqual(0, SpriteBatch.Apply(paths, recipe), "A second Apply has nothing to do.");
        }

        [Test]
        public void UndoLast_PutsTheOldImportSettingsBack()
        {
            SpriteBatch.Apply(paths, new SpriteRecipe());
            Assert.IsTrue(SpriteBatch.CanUndo);

            Assert.AreEqual(3, SpriteBatch.UndoLast());

            var importer = (TextureImporter)AssetImporter.GetAtPath(paths[0]);
            Assert.AreEqual(TextureImporterType.Default, importer.textureType);
            Assert.IsTrue(importer.mipmapEnabled);
            Assert.AreEqual(2048, importer.maxTextureSize);
            Assert.IsFalse(SpriteBatch.CanUndo);
        }

        [Test]
        public void PlanRename_FillsThePattern()
        {
            List<RenameStep> plan = SpriteBatch.PlanRename(paths, "coin_{n:00}", 1);
            CollectionAssert.AreEqual(new[] { "coin_01", "coin_02", "coin_03" }, plan.Select(s => s.NewName));

            plan = SpriteBatch.PlanRename(paths, "ui_{name}_{n}", 7);
            CollectionAssert.AreEqual(new[] { "ui_IMG_0041_7", "ui_IMG_0042_8", "ui_final_FINAL2_9" }, plan.Select(s => s.NewName));
            Assert.IsEmpty(SpriteBatch.RenameProblems(plan));
        }

        [Test]
        public void RenameProblems_CatchesNamesThatCollide_OrAreEmpty()
        {
            Assert.IsTrue(SpriteBatch.RenameProblems(SpriteBatch.PlanRename(paths, "coin", 1)).Any(p => p.Contains("3 files would be called coin")));
            Assert.IsTrue(SpriteBatch.RenameProblems(SpriteBatch.PlanRename(paths, "", 1)).Any(p => p.Contains("empty name")));
            Assert.AreEqual(0, SpriteBatch.Rename(SpriteBatch.PlanRename(paths, "coin", 1)), "A plan with problems renames nothing.");
            Assert.IsTrue(File.Exists(paths[0]));
        }

        [Test]
        public void Rename_KeepsTheAsset_AndUndoGivesTheOldNamesBack()
        {
            string guid = AssetDatabase.AssetPathToGUID(paths[0]);

            Assert.AreEqual(3, SpriteBatch.Rename(SpriteBatch.PlanRename(paths, "coin_{n:00}", 1)));
            Assert.AreEqual($"{Folder}/coin_01.png", AssetDatabase.GUIDToAssetPath(guid), "Same asset, new name: references to it still work.");

            Assert.AreEqual(3, SpriteBatch.UndoLast());
            Assert.AreEqual(paths[0], AssetDatabase.GUIDToAssetPath(guid));
        }
    }
}

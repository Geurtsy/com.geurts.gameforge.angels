// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Geurts.GameForge.Angels.Editor;
using Geurts.GameForge.God;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Geurts.GameForge.Examples.Tests
{
    /// <summary>Exercises the public organization recipe with disposable asset GUIDs and controlled confirmation.</summary>
    public sealed class AngelsIntegrationRecipeTests
    {
        /// <summary>Verifies preview, cancel, confirmed move and retained meta bytes with the real owner service.</summary>
        [Test] public void ReviewedOrganizationPreservesGuidAndCancellation()
        {
            BrickHost.Initialize(); Assert.That(AngelsOperations.UnavailableReason, Is.Null);
            string suffix = Guid.NewGuid().ToString("N").Substring(0, 8);
            string folder = "Assets/RecipeMove_" + suffix, source = folder + "/MAT_Recipe_Effect" + suffix + ".mat";
            var scenes = EditorSceneManager.GetSceneManagerSetup();
            var fixtureScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            string scenePath = "Assets/_Project/Scenes/Test/SCN_Recipe_Organization" + suffix + ".unity";
            Directory.CreateDirectory(Path.GetDirectoryName(scenePath));
            Directory.CreateDirectory("Assets/_Project/Materials");
            AssetDatabase.Refresh();
            Assert.That(EditorSceneManager.SaveScene(fixtureScene, scenePath), Is.True, scenePath);
            AssetDatabase.CreateFolder("Assets", folder.Substring(7));
            AssetDatabase.CreateAsset(new Material(Shader.Find("Hidden/InternalErrorShader")), source);
            string destination = null;
            try
            {
                var rows = GameAssetOrganization.Preview(new[] { source }); Assert.That(rows.Count, Is.EqualTo(1));
                var row = rows.Single(); destination = row.Destination; Assert.That(destination, Is.Not.Empty, row.Outcome);
                var meta = File.ReadAllBytes(source + ".meta"); Assert.That(File.Exists(source), Is.True);
                row.PathReferencesReviewed = true;
                AngelsConfirmation.OpenedForTests = window => window.DismissForTests();
                Assert.That(GameAssetOrganization.ApplyReviewed(rows), Does.Contain("cancelled")); Assert.That(File.Exists(source), Is.True);
                AngelsConfirmation.OpenedForTests = window =>
                { typeof(AngelsConfirmation).GetField("_confirmed", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(window, true); window.DismissForTests(); };
                Assert.That(GameAssetOrganization.ApplyReviewed(rows), Does.Contain("Verified 1"));
                Assert.That(AssetDatabase.GUIDToAssetPath(row.Guid), Is.EqualTo(destination)); Assert.That(File.ReadAllBytes(destination + ".meta"), Is.EqualTo(meta));
            }
            finally
            {
                AngelsConfirmation.OpenedForTests = null;
                if (!string.IsNullOrEmpty(destination)) AssetDatabase.DeleteAsset(destination);
                AssetDatabase.DeleteAsset(folder);
                if (scenes.Any(scene => scene.isLoaded && scene.isActive && !string.IsNullOrEmpty(scene.path))) EditorSceneManager.RestoreSceneManagerSetup(scenes);
                else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                AssetDatabase.DeleteAsset(scenePath);
            }
        }
    }
}

// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Geurts.GameForge.Angels.Editor;
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Geurts.GameForge.Angels.Tests
{
    /// <summary>Exercises Angels Asset Move behavior with isolated inputs and owned fixture cleanup.</summary>
    public sealed class AngelsAssetMoveTests
    {
        private string _sourceRoot, _scenePath, _suffix;
        private SceneSetup[] _scenes;
        private readonly string _root = Path.GetDirectoryName(Application.dataPath);
        private string[] _targets;
        /// <summary>Creates isolated fixture inputs and captures state needed for restoration after this test.</summary>
        [SetUp] public void Setup()
        {
            BrickHost.Initialize();
            if (AngelsOperations.UnavailableReason != null) Assert.Ignore(AngelsOperations.UnavailableReason);
            _suffix = Guid.NewGuid().ToString("N").Substring(0, 8); _sourceRoot = "Assets/AngelsMoveFixture_" + _suffix;
            _scenePath = "Assets/_Project/Testing/SCN_AngelsMoveTest_" + _suffix + ".unity";
            _scenes = EditorSceneManager.GetSceneManagerSetup();
            var clean = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Directory.CreateDirectory("Assets/_Project/Testing"); AssetDatabase.Refresh();
            EditorSceneManager.SaveScene(clean, _scenePath);
            Directory.CreateDirectory(_sourceRoot); Directory.CreateDirectory("Assets/_Project/Materials"); AssetDatabase.Refresh();
            _targets = new[] { "Assets/_Project/Materials/MAT_AngelsMoveA_" + _suffix + ".mat", "Assets/_Project/Materials/MAT_AngelsMoveB_" + _suffix + ".mat" };
            foreach (string name in new[] { "A", "B" })
                AssetDatabase.CreateAsset(new Material(Shader.Find("Hidden/InternalErrorShader")), _sourceRoot + "/MAT_AngelsMove" + name + "_" + _suffix + ".mat");
            AssetDatabase.SaveAssets();
        }
        /// <summary>Restores retained fixture state and removes only resources created by this test.</summary>
        [TearDown] public void Cleanup()
        {
            AngelsConfirmation.OpenedForTests = null; AngelsAssetMoves.CancelProgress = null;
            if (_scenes != null && _scenes.Any(scene => scene.isLoaded && scene.isActive && !string.IsNullOrEmpty(scene.path))) EditorSceneManager.RestoreSceneManagerSetup(_scenes);
            else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            foreach (string path in _targets ?? Array.Empty<string>()) AssetDatabase.DeleteAsset(path);
            AssetDatabase.DeleteAsset(_sourceRoot); AssetDatabase.DeleteAsset(_scenePath);
        }
        /// <summary>Accepts the opened move confirmation through its isolated test seam.</summary>
        private static void Accept(AngelsConfirmation window)
        { typeof(AngelsConfirmation).GetField("_confirmed", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(window, true); window.DismissForTests(); }
        /// <summary>Builds the two admissible move rows shared by the fixture tests.</summary>
        private AngelsAssetMove[] Preview() { var rows = AngelsAssetMoves.Preview(new[] { _sourceRoot + "/MAT_AngelsMoveA_" + _suffix + ".mat", _sourceRoot + "/MAT_AngelsMoveB_" + _suffix + ".mat" }).ToArray(); Assert.That(rows.All(row => !string.IsNullOrEmpty(row.Destination)), Is.True, string.Join("\n", rows.Select(row => row.Outcome))); return rows; }
        /// <summary>Asserts preview Is Read Only And Apply Retains Guid And Meta using isolated fixture state.</summary>
        [Test] public void PreviewIsReadOnlyAndApplyRetainsGuidAndMeta()
        {
            var rows = Preview(); Assert.That(rows.All(row => !string.IsNullOrEmpty(row.Destination)), Is.True);
            var metas = rows.Select(row => File.ReadAllBytes(row.Source + ".meta")).ToArray();
            Assert.That(rows.All(row => File.Exists(row.Source)), Is.True);
            foreach (var row in rows) row.PathReferencesReviewed = true;
            AngelsConfirmation.OpenedForTests = Accept;
            Assert.That(AngelsAssetMoves.Apply(rows), Does.Contain("Verified 2"));
            for (int index = 0; index < rows.Length; index++)
            {
                Assert.That(AssetDatabase.GUIDToAssetPath(rows[index].Guid), Is.EqualTo(rows[index].Destination));
                Assert.That(File.ReadAllBytes(rows[index].Destination + ".meta"), Is.EqualTo(metas[index]));
            }
        }
        /// <summary>Asserts cancel Default Leaves All Sources And Partial Cancellation Reports Completed Moves using isolated fixture state.</summary>
        [Test] public void CancelDefaultLeavesAllSourcesAndPartialCancellationReportsCompletedMoves()
        {
            var rows = Preview(); foreach (var row in rows) row.PathReferencesReviewed = true;
            AngelsConfirmation.OpenedForTests = window => window.DismissForTests();
            Assert.That(AngelsAssetMoves.Apply(rows), Does.Contain("cancelled"));
            Assert.That(rows.All(row => File.Exists(row.Source)), Is.True);
            AngelsConfirmation.OpenedForTests = Accept;
            AngelsAssetMoves.CancelProgress = (_, __, fraction) => fraction > 0;
            Assert.That(AngelsAssetMoves.Apply(rows), Does.Contain("Cancelled after 1"));
            Assert.That(AssetDatabase.GUIDToAssetPath(rows[0].Guid), Is.EqualTo(rows[0].Destination));
            Assert.That(AssetDatabase.GUIDToAssetPath(rows[1].Guid), Is.EqualTo(rows[1].Source));
        }
        /// <summary>Asserts source Drift Is Blocked Without Moving using isolated fixture state.</summary>
        [Test] public void SourceDriftIsBlockedWithoutMoving()
        {
            var rows = Preview(); foreach (var row in rows) row.PathReferencesReviewed = true;
            var material = AssetDatabase.LoadAssetAtPath<Material>(rows[0].Source); material.name = "Changed material"; EditorUtility.SetDirty(material); AssetDatabase.SaveAssets();
            Assert.Throws<IOException>(() => AngelsAssetMoves.Apply(rows));
            Assert.That(File.Exists(rows[0].Source), Is.True);
        }
        /// <summary>Asserts guidance Changed During Review Blocks Every Move using isolated fixture state.</summary>
        [Test] public void GuidanceChangedDuringReviewBlocksEveryMove()
        {
            var rows = Preview(); foreach (var row in rows) row.PathReferencesReviewed = true;
            string path = Path.Combine(_root, "GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureDefinition.json");
            byte[] before = File.ReadAllBytes(path);
            AngelsConfirmation.OpenedForTests = window => { File.AppendAllText(path, "\n"); Accept(window); };
            try { Assert.Throws<InvalidOperationException>(() => AngelsAssetMoves.Apply(rows)); Assert.That(rows.All(row => File.Exists(row.Source)), Is.True); }
            finally { File.WriteAllBytes(path, before); }
        }
        /// <summary>Asserts non Code Types And Occupied Destinations Stay Visible Without Writes using isolated fixture state.</summary>
        [Test] public void NonCodeTypesAndOccupiedDestinationsStayVisibleWithoutWrites()
        {
            Directory.CreateDirectory("Assets/_Project/Data/Tables");
            AssetDatabase.Refresh();
            File.WriteAllText(_sourceRoot + "/DATA_Excluded.txt", "// fixture");
            AssetDatabase.ImportAsset(_sourceRoot + "/DATA_Excluded.txt");
            var excluded = AngelsAssetMoves.Preview(new[] { _sourceRoot + "/DATA_Excluded.txt" }).Single();
            Assert.That(excluded.Outcome, Is.EqualTo("Not applied"));
            Assert.That(excluded.Destination, Does.StartWith("Assets/_Project/Data/Tables/"));
            var rows = Preview(); foreach (var row in rows) row.PathReferencesReviewed = true;
            File.WriteAllText(rows[0].Destination, "occupied");
            Assert.Throws<IOException>(() => AngelsAssetMoves.Apply(rows));
            Assert.That(File.ReadAllText(rows[0].Destination), Is.EqualTo("occupied"));
        }
    }
}

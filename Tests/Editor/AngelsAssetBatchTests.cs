// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Geurts.GameForge.Angels.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.TestTools;

namespace Geurts.GameForge.Angels.Tests
{
    public sealed partial class AngelsAutoSortTests
    {
        /// <summary>Moves the isolated source folder into the explicit current-assets scan root.</summary>
        private void UsePrimaryScope()
        {
            string target = "Assets/_Project/AngelsBatch_" + _suffix; Assert.That(AssetDatabase.MoveAsset(_source, target), Is.Empty); _source = target; _scene = _source + "/SCN_AutoSort_Fixture.unity";
        }
        /// <summary>Excludes other fixture files and the scene so only this test's assets can participate.</summary>
        private void IgnoreOutsideTestScope() => AngelsAutoSort.SaveIgnores(AssetDatabase.FindAssets("", new[] { "Assets/_Project" }).Where(guid => { string p = AssetDatabase.GUIDToAssetPath(guid); return !AssetDatabase.IsValidFolder(p) && (!p.StartsWith(_source + "/", StringComparison.Ordinal) || p == _scene); }).ToArray());
        /// <summary>Current scans retain stable path order and honor live folder and individual exclusions across moves.</summary>
        [Test]
        public void CurrentScanRetainsOrderAndExclusionIdentity()
        {
            UsePrimaryScope();
            string excludedFolder = _source + "/Excluded";
            string neighboringFolder = _source + "/ExcludedNeighbor";
            CreateFolder(excludedFolder);
            CreateFolder(neighboringFolder);
            string earlier = AssetDatabase.AssetPathToGUID(Material(neighboringFolder, name: "alpha"));
            string later = AssetDatabase.AssetPathToGUID(Material(name: "zulu"));
            string excludedChild = AssetDatabase.AssetPathToGUID(Material(excludedFolder));
            string excludedAsset = AssetDatabase.AssetPathToGUID(Material(name: "hidden"));
            string excludedFolderGuid = AssetDatabase.AssetPathToGUID(excludedFolder);
            string missing = Guid.NewGuid().ToString("N");
            string[] candidates = { later, excludedChild, excludedFolderGuid, earlier, missing, excludedAsset };
            string[] exclusions = { excludedFolderGuid, excludedAsset, missing };

            Assert.That(AngelsAssetBatch.CollectCurrentAssets(candidates, exclusions), Is.EqualTo(new[] { earlier, later }));
            string movedFolder = _source + "/MovedExcluded";
            Assert.That(AssetDatabase.MoveAsset(excludedFolder, movedFolder), Is.Empty);
            Assert.That(AssetDatabase.GUIDToAssetPath(excludedChild), Does.StartWith(movedFolder + "/"));
            Assert.That(AngelsAssetBatch.Eligible(AssetDatabase.GUIDToAssetPath(excludedChild), exclusions), Is.False);
            Assert.That(AngelsAssetBatch.CollectCurrentAssets(candidates, exclusions), Is.EqualTo(new[] { earlier, later }));
        }
        /// <summary>Additional script formats stay protected even when discovered within primary folders.</summary>
        /// <param name="extension">Caller-supplied string input selecting the extension for this operation.</param>
        [TestCase(".lua"), TestCase(".py"), TestCase(".ps1")]
        public void CurrentScanPreservesAdditionalScriptFormats(string extension)
        {
            UsePrimaryScope(); string path = _source + "/source" + extension; File.WriteAllText(path, "source code"); AssetDatabase.ImportAsset(path); Track(path);
            Assert.That(AngelsAssetBatch.Eligible(path, Array.Empty<string>()), Is.False);
        }
        /// <summary>Saved exclusion API is explicit, detached and excludes its own asset identity.</summary>
        [Test] public void IgnoreApiPersistsDetachedAssetIdentities()
        {
            string path = Material(); AngelsAssetBatch.SetIgnoredAssets(new[] { AssetDatabase.LoadMainAssetAtPath(path) });
            var ids = AngelsAssetBatch.InspectIgnoredAssetGuids(); Assert.That(ids, Does.Contain(AssetDatabase.AssetPathToGUID(path))); ids[0] = "changed";
            Assert.That(AngelsAssetBatch.InspectIgnoredAssetGuids(), Does.Not.Contain("changed")); Assert.That(AngelsAutoSort.Ignored(path), Is.True);
        }
        /// <summary>Built-in preview textures do not prevent naming a regular first-party material.</summary>
        [Test] public void BuiltinMaterialTextureUsesLabelledSwatchEvidence()
        {
            string path = _source + "/builtin.mat"; var shader = UnityEngine.Shader.Find("Standard"); Assert.That(shader, Is.Not.Null);
            var material = new UnityEngine.Material(shader); material.mainTexture = UnityEngine.Texture2D.whiteTexture;
            AssetDatabase.CreateAsset(material, path); AssetDatabase.SaveAssets(); Track(path);
            var input = AngelsCodexNaming.Prepare(path, CodexRules()); Assert.That(input.Preview, Is.Not.Null);
            Assert.That(input.Evidence.VisualSource, Is.Null.Or.Empty); Assert.That(input.Prompt, Does.Contain("Flat material color swatch"));
        }
        /// <summary>Organisation preserves authored UI placement rather than flattening correctly placed assets.</summary>
        [Test] public void CurrentReorganisationPreservesAuthoredDomains()
        {
            CreateFolder("Assets/_Project/UI"); CreateFolder("Assets/_Project/UI/Batch_" + _suffix);
            string folder = "Assets/_Project/UI/Batch_" + _suffix, path = Material(folder);
            try { Assert.That(AngelsAssetBatch.ReorganisationFolder(path), Is.EqualTo(folder)); }
            finally { AssetDatabase.DeleteAsset(folder); }
        }
        /// <summary>Drives Editor updates until the reviewed batch finishes or its fixture deadline expires.</summary>
        /// <param name="seconds">Maximum wait for the selected isolated workload.</param>
        /// <returns>A test routine verifying the owner stopped without a failed asset.</returns>
        private IEnumerator FinishAssetBatch(int seconds = 360)
        {
            bool renaming = AngelsAssetBatch.InspectRenaming().Running;
            double limit = EditorApplication.timeSinceStartup + seconds;
            while (AngelsAssetBatch.Running && EditorApplication.timeSinceStartup < limit) { AngelsAssetBatch.Tick(); yield return null; }
            Assert.That(AngelsAssetBatch.Running, Is.False);
            var result = renaming ? AngelsAssetBatch.InspectRenaming() : AngelsAssetBatch.InspectReorganising();
            Assert.That(result.Failed, Is.Zero, result.Detail);
        }
        /// <summary>Occupied original and numbered files survive a current scan; a second scan retains each allocated GUID identity.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest] public IEnumerator CurrentDuplicateNumbersRetainOriginalAndRepeatScanNames()
        {
            UsePrimaryScope();
            string original = Material(name: "MAT_Project_OrbWavesAndSparks"), numbered = Material(name: "MAT_Project_OrbWavesAndSparks_0");
            string incoming = Material(name: "raw effect"); string guid = AssetDatabase.AssetPathToGUID(incoming);
            byte[] originalBytes = File.ReadAllBytes(original), numberedBytes = File.ReadAllBytes(numbered), meta = File.ReadAllBytes(incoming + ".meta");
            IgnoreOutsideTestScope(); AngelsAutoSort.SaveIgnores(AngelsAutoSort.ReadIgnores().Concat(new[] { AssetDatabase.AssetPathToGUID(original), AssetDatabase.AssetPathToGUID(numbered) }).ToArray());
            AngelsCodexNaming.TransportForTests = (_, __) => Task.FromResult(GoodReply("OrbWavesAndSparks", "MAT", "Project"));
            Assert.That(AngelsAssetBatch.RenameCurrent(CodexRules(), true), Is.True); yield return FinishAssetBatch();
            string final = _source + "/MAT_Project_OrbWavesAndSparks_1.mat";
            Assert.That(AssetDatabase.GUIDToAssetPath(guid), Is.EqualTo(final)); Assert.That(File.ReadAllBytes(final + ".meta"), Is.EqualTo(meta));
            Assert.That(File.ReadAllBytes(original), Is.EqualTo(originalBytes)); Assert.That(File.ReadAllBytes(numbered), Is.EqualTo(numberedBytes));
            AssetDatabase.DeleteAsset(original);
            Assert.That(AngelsAssetBatch.RenameCurrent(CodexRules(), true), Is.True); yield return FinishAssetBatch();
            Assert.That(AssetDatabase.GUIDToAssetPath(guid), Is.EqualTo(final)); Assert.That(AngelsAssetBatch.InspectRenaming().Percentage, Is.EqualTo(100));
        }
        /// <summary>Explicit scan renames existing files in place without turning on either import option and retains exact metadata bytes.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest] public IEnumerator CurrentScanRenamesInPlaceAndMeasuresCompletion()
        {
            UsePrimaryScope();
            string path = Icon(), guid = AssetDatabase.AssetPathToGUID(path); byte[] meta = File.ReadAllBytes(path + ".meta"); IgnoreOutsideTestScope();
            AngelsCodexNaming.TransportForTests = (_, __) => Task.FromResult(GoodReply());
            Assert.That(AngelsAssetBatch.RenameCurrent(CodexRules(), true), Is.True); Assert.That(AngelsAssetBatch.InspectRenaming().Total, Is.EqualTo(1));
            yield return FinishAssetBatch(); string target = AssetDatabase.GUIDToAssetPath(guid);
            Assert.That(Path.GetDirectoryName(target), Is.EqualTo(Path.GetDirectoryName(path))); Assert.That(target, Does.EndWith("TEX_UserInterface_GreenTriangle.png"));
            Assert.That(File.ReadAllBytes(target + ".meta"), Is.EqualTo(meta)); Assert.That(AngelsAssetBatch.InspectRenaming().Percentage, Is.EqualTo(100));
            Assert.That(AngelsAutoRename.Inspect().Enabled || AngelsAutoSort.Inspect().Settings.Enabled, Is.False);
        }
        /// <summary>A source above the former size limit retains tail-byte drift protection and no longer stops a current naming scan.</summary>
        /// <returns>The isolated current-assets scan with controlled naming replies and no paid requests.</returns>
        [UnityTest] public IEnumerator CurrentScanNamesLargeAssetAndDetectsTailDrift()
        {
            UsePrimaryScope();
            string path = Icon(label: "large icon"), following = Icon(label: "small icon");
            string guid = AssetDatabase.AssetPathToGUID(path), followingGuid = AssetDatabase.AssetPathToGUID(following);
            byte[] metadata = File.ReadAllBytes(path + ".meta");
            // A PNG's trailing padding preserves its preview while exercising the full on-disk source identity.
            using (var stream = File.Open(path, FileMode.Open, FileAccess.Write)) stream.SetLength(64L * 1024 * 1024 + 1);
            var rules = CodexRules();
            var prepared = AngelsCodexNaming.Prepare(path, rules);
            string sourceHash = prepared.Evidence.SourceHash;
            using (var stream = File.Open(path, FileMode.Open, FileAccess.Write)) { stream.Position = stream.Length - 1; stream.WriteByte(1); }
            Assert.Throws<InvalidOperationException>(() => prepared.Evidence.RequireCurrent(rules));
            using (var stream = File.Open(path, FileMode.Open, FileAccess.Write)) { stream.Position = stream.Length - 1; stream.WriteByte(0); }
            prepared.Evidence.RequireCurrent(rules);
            IgnoreOutsideTestScope();
            int requests = 0;
            AngelsCodexNaming.TransportForTests = (_, __) => { requests++; return Task.FromResult(GoodReply()); };
            Assert.That(AngelsAssetBatch.RenameCurrent(rules, true), Is.True);
            yield return FinishAssetBatch();
            string destination = AssetDatabase.GUIDToAssetPath(guid);
            Assert.That(destination, Is.Not.EqualTo(path));
            Assert.That(AssetDatabase.GUIDToAssetPath(followingGuid), Is.Not.EqualTo(following));
            Assert.That(new FileInfo(destination).Length, Is.EqualTo(64L * 1024 * 1024 + 1));
            Assert.That(AngelsCodexNaming.FileHash(destination), Is.EqualTo(sourceHash));
            Assert.That(File.ReadAllBytes(destination + ".meta"), Is.EqualTo(metadata));
            Assert.That(requests, Is.EqualTo(2));
            Assert.That(AngelsAssetBatch.InspectRenaming().Completed, Is.EqualTo(2));
            Assert.That(AngelsAssetBatch.InspectRenaming().Percentage, Is.EqualTo(100));
        }

        /// <summary>Folder exclusions are recursive and follow folder moves; individual exclusions follow GUIDs.</summary>
        [Test] public void IgnoreIdentitiesFollowMovesAndRespectFolderBoundaries()
        {
            CreateFolder(_source + "/Ignored"); CreateFolder(_source + "/IgnoredSibling"); string file = Material(_source + "/Ignored"); string sibling = Material(_source + "/IgnoredSibling");
            string folderGuid = AssetDatabase.AssetPathToGUID(_source + "/Ignored"), assetGuid = AssetDatabase.AssetPathToGUID(sibling);
            AngelsAutoSort.SaveIgnores(new[] { folderGuid, assetGuid }); Assert.That(AngelsAutoSort.Ignored(file), Is.True); Assert.That(AngelsAutoSort.Ignored(_source + "/IgnoredSibling/other.mat"), Is.False);
            Assert.That(AssetDatabase.MoveAsset(_source + "/Ignored", _source + "/MovedIgnore"), Is.Empty); Assert.That(AngelsAutoSort.Ignored(_source + "/MovedIgnore/" + Path.GetFileName(file)), Is.True);
            Assert.That(AngelsAutoSort.Ignored(sibling), Is.True);
        }
        /// <summary>Reorganisation never sends naming requests or changes filenames.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest] public IEnumerator CurrentReorganisationRetainsNamesAndHasIndependentProgress()
        {
            UsePrimaryScope();
            string path = Material(), guid = AssetDatabase.AssetPathToGUID(path); IgnoreOutsideTestScope(); int calls = 0;
            AngelsCodexNaming.TransportForTests = (_, __) => { calls++; return Task.FromResult(GoodReply()); };
            Assert.That(AngelsAssetBatch.ReorganiseCurrent(true), Is.True); yield return FinishAssetBatch();
            Assert.That(AssetDatabase.GUIDToAssetPath(guid), Is.EqualTo("Assets/_Project/Materials/" + Path.GetFileName(path))); Assert.That(calls, Is.Zero);
            Assert.That(AngelsAssetBatch.InspectReorganising().Percentage, Is.EqualTo(100));
        }
        /// <summary>Cancellation cannot apply a late reply or silently finish the outstanding queue.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest] public IEnumerator CurrentRenameCancellationDropsLateReply()
        {
            UsePrimaryScope();
            string path = Icon(), guid = AssetDatabase.AssetPathToGUID(path); IgnoreOutsideTestScope(); var reply = new TaskCompletionSource<AngelsCodexReply>();
            AngelsCodexNaming.TransportForTests = (_, __) => reply.Task; Assert.That(AngelsAssetBatch.RenameCurrent(CodexRules(), true), Is.True); AngelsAssetBatch.Tick();
            AngelsAssetBatch.Cancel(); reply.SetResult(GoodReply()); yield return null; AngelsAssetBatch.Tick();
            Assert.That(AssetDatabase.GUIDToAssetPath(guid), Is.EqualTo(path)); Assert.That(AngelsAssetBatch.InspectRenaming().Completed, Is.Zero); Assert.That(AngelsAssetBatch.InspectRenaming().Detail, Does.Contain("Cancelled"));
        }
        /// <summary>Stops a pending naming request on a same-size guidance edit even when its write time is restored.</summary>
        /// <returns>The isolated scan with a held transport reply that must never rename the asset.</returns>
        [UnityTest]
        public IEnumerator CurrentRenameRejectsSameSizeGuidanceDriftWhileWaiting()
        {
            UsePrimaryScope();
            string path = Icon();
            string guid = AssetDatabase.AssetPathToGUID(path);
            IgnoreOutsideTestScope();
            string naming = Path.Combine(AngelsOperations.ProjectRoot,
                "GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsNamingTechnique.md");
            byte[] original = File.ReadAllBytes(naming);
            byte[] changed = (byte[])original.Clone();
            changed[changed.Length - 1] ^= 1;
            DateTime writeTime = File.GetLastWriteTimeUtc(naming);
            var started = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
            var reply = new TaskCompletionSource<AngelsCodexReply>(TaskCreationOptions.RunContinuationsAsynchronously);
            AngelsCodexNaming.TransportForTests = (_, token) =>
            {
                started.TrySetResult(token);
                return reply.Task;
            };

            try
            {
                Assert.That(AngelsAssetBatch.RenameCurrent(CodexRules(), true), Is.True);
                AngelsAssetBatch.Tick();
                double deadline = EditorApplication.timeSinceStartup + 30;
                while (!started.Task.IsCompleted && EditorApplication.timeSinceStartup < deadline)
                    yield return null;
                Assert.That(started.Task.Status, Is.EqualTo(TaskStatus.RanToCompletion));

                File.WriteAllBytes(naming, changed);
                File.SetLastWriteTimeUtc(naming, writeTime);
                AngelsAssetBatch.Tick();

                var stopped = AngelsAssetBatch.InspectRenaming();
                Assert.That(stopped.Running, Is.False);
                Assert.That(stopped.Completed, Is.Zero);
                Assert.That(stopped.Failed, Is.EqualTo(1));
                Assert.That(stopped.Detail, Does.Contain("Guidance, game design or exclusions changed"));
                Assert.That(started.Task.Result.IsCancellationRequested, Is.True);
            }
            finally
            {
                File.WriteAllBytes(naming, original);
                File.SetLastWriteTimeUtc(naming, writeTime);
                reply.TrySetResult(GoodReply());
            }

            yield return null;
            AngelsAssetBatch.Tick();
            Assert.That(AssetDatabase.GUIDToAssetPath(guid), Is.EqualTo(path));
        }

        /// <summary>A current scan streams more than 128 assets through one request at a time instead of failing the automatic queue bound.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest, Timeout(600000)] public IEnumerator CurrentScanStreamsBeyondImportQueueLimit()
        {
            UsePrimaryScope();
            for (int i = 0; i < 130; i++) Material(name: "raw" + i + _suffix); IgnoreOutsideTestScope(); int calls = 0;
            AngelsCodexNaming.TransportForTests = (input, _) => { calls++; return Task.FromResult(GoodReply("ImportedMaterial", "MAT", "Project")); };
            // Leave time for the complete 130-file preservation check on slower Windows hosts
            // within this case's existing ten-minute timeout. Smaller batches retain their limit.
            Assert.That(AngelsAssetBatch.RenameCurrent(CodexRules(), true), Is.True); Assert.That(AngelsAssetBatch.InspectRenaming().Total, Is.EqualTo(130)); yield return FinishAssetBatch(540);
            Assert.That(calls, Is.EqualTo(130)); Assert.That(AngelsAssetBatch.InspectRenaming().Completed, Is.EqualTo(130)); Assert.That(AngelsAssetBatch.InspectRenaming().Percentage, Is.EqualTo(100));
            Assert.That(File.Exists(_source + "/MAT_Project_ImportedMaterial.mat"), Is.True);
            Assert.That(File.Exists(_source + "/MAT_Project_ImportedMaterial_0.mat"), Is.True);
            Assert.That(File.Exists(_source + "/MAT_Project_ImportedMaterial_99.mat"), Is.True);
            Assert.That(File.Exists(_source + "/MAT_Project_ImportedMaterial_128.mat"), Is.True);
            Assert.That(File.Exists(_source + "/MAT_Project_ImportedMaterial_129.mat"), Is.False);
        }
    }
}

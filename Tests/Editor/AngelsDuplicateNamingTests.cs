// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Geurts.GameForge.Angels.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Geurts.GameForge.Angels.Tests
{
    public sealed partial class AngelsAutoSortTests
    {
        /// <summary>Local numbering protects occupied assets, orphan metadata, directories and pending case-colliding paths without truncating descriptions.</summary>
        /// <param name="kind">The occupied destination kind: asset, metadata, folder or reserved plan.</param>
        [TestCase("asset"), TestCase("meta"), TestCase("folder"), TestCase("reserved")]
        public void DuplicateAllocationProtectsAllDestinationKinds(string kind)
        {
            string source = Material(name: "raw"), stem = "MAT_Project_OrbWavesAndSparks", target = _source + "/" + stem + ".mat";
            string first = _source + "/" + stem + "_0.mat"; Material(name: stem);
            string[] reserved = Array.Empty<string>();
            if (kind == "asset") Material(name: stem + "_0");
            if (kind == "meta") File.WriteAllText(first + ".meta", "protected orphan metadata");
            if (kind == "folder") CreateFolder(first);
            if (kind == "reserved") reserved = new[] { first.ToUpperInvariant() };
            try
            {
                var proof = new AngelsCodexName { Name = stem, Reason = "Observed effect", Guid = AssetDatabase.AssetPathToGUID(source) };
                Assert.That(AngelsNamingDestination.Allocate(source, _source, proof, reserved), Is.EqualTo(_source + "/" + stem + "_1.mat"));
                Assert.That(proof.Name, Is.EqualTo(stem + "_1")); Assert.That(File.Exists(source), Is.True); Assert.That(File.Exists(target), Is.True);
                if (kind == "meta") Assert.That(File.ReadAllText(first + ".meta"), Is.EqualTo("protected orphan metadata"));
            }
            finally { if (kind == "meta") File.Delete(first + ".meta"); }
        }

        /// <summary>Allocation never strips meaningful digits or nests an earlier allocated version after destination drift.</summary>
        [Test] public void DuplicateAllocationPreservesDescriptionDigitsAndAvoidsNestedNumbers()
        {
            string source = Material(name: "raw"); Material(name: "MAT_Project_Sparks2D"); Material(name: "MAT_Project_Sparks2D_0"); Material(name: "MAT_Project_Sparks2D_1");
            var proof = new AngelsCodexName { Name = "MAT_Project_Sparks2D_1", Reason = "Observed effect" };
            Assert.That(AngelsNamingDestination.Allocate(source, _source, proof), Is.EqualTo(_source + "/MAT_Project_Sparks2D_2.mat"));
        }

        /// <summary>A maximum-length semantic description remains intact when a numeric segment is required.</summary>
        [Test] public void DuplicateAllocationRetainsEntireBoundedDescription()
        {
            string source = Material(name: "raw"), stem = "MAT_Project_" + new string('A', 80); Material(name: stem);
            var proof = new AngelsCodexName { Name = stem, Reason = "Observed effect" };
            AngelsNamingDestination.Allocate(source, _source, proof);
            Assert.That(proof.Name, Is.EqualTo(stem + "_0")); Assert.DoesNotThrow(() => AngelsAssetNames.ValidateCodexName(source, CodexRules(), proof.Name));
        }

        /// <summary>Numbered source names survive repeat inference even if the original unsuffixed member was deleted.</summary>
        [Test] public void DuplicateAllocationRetainsAnExistingNumberedIdentity()
        {
            string source = Material(name: "MAT_Project_OrbWavesAndSparks_7");
            var proof = new AngelsCodexName { Name = "MAT_Project_OrbWavesAndSparks", Reason = "Observed effect" };
            Assert.That(AngelsNamingDestination.Allocate(source, _source, proof), Is.EqualTo(source));
            Assert.That(proof.Name, Is.EqualTo("MAT_Project_OrbWavesAndSparks_7"));
        }

        /// <summary>Authored versions survive semantic recategorization and destination-folder changes.</summary>
        /// <param name="number">The exact decimal segment to preserve without padding.</param>
        [TestCase("7"), TestCase("007"), TestCase("0"), TestCase("00"), TestCase("125"), TestCase("000125")]
        public void ExistingVersionSurvivesSemanticAndFolderChanges(string number)
        {
            string source = Material(name: "MAT_Project_OrbWavesAndSparks_" + number);
            number = number.TrimStart('0'); if (number.Length == 0) number = "0";
            string folder = _source + "/Destination"; CreateFolder(folder);
            var proof = new AngelsCodexName { Name = "MAT_Spirits_Sparks2D", Reason = "Observed effect" };
            Assert.That(AngelsNamingDestination.Allocate(source, folder, proof), Is.EqualTo(folder + "/MAT_Spirits_Sparks2D_" + number + ".mat"));
            Assert.That(proof.Name, Is.EqualTo("MAT_Spirits_Sparks2D_" + number));
            Assert.DoesNotThrow(() => AngelsAssetNames.ValidateCodexName(source, CodexRules(), proof.Name));
            Assert.That(File.Exists(source), Is.True);
        }

        /// <summary>Only an existing canonical final number supplies a version; descriptive digits remain semantic text.</summary>
        /// <param name="original">The source identity whose digits must not become a version.</param>
        [TestCase("MAT_Project_Sparks2D"), TestCase("raw effect 7"), TestCase("MAT_Project_Sparks_Final"), TestCase("MAT_Project_Sparks_1_2")]
        public void NonVersionDigitsDoNotBecomeNumericSuffixes(string original)
        {
            string source = Material(name: original);
            var proof = new AngelsCodexName { Name = "MAT_Spirits_Sparks2D", Reason = "Observed effect" };
            Assert.That(AngelsNamingDestination.Allocate(source, _source, proof), Is.EqualTo(_source + "/MAT_Spirits_Sparks2D.mat"));
        }

        /// <summary>A colliding authored version gets a reported free number without overwriting or nesting.</summary>
        [Test] public void ExistingVersionCollisionUsesFreeNumberAndStableRetry()
        {
            string source = Material(name: "MAT_Project_OrbWavesAndSparks_7");
            string occupied = Material(name: "MAT_Spirits_Sparks2D_7"); byte[] bytes = File.ReadAllBytes(occupied);
            var proof = new AngelsCodexName { Name = "MAT_Spirits_Sparks2D", Reason = "Observed effect" };
            string allocated = AngelsNamingDestination.Allocate(source, _source, proof);
            Assert.That(allocated, Is.EqualTo(_source + "/MAT_Spirits_Sparks2D_0.mat"));
            Assert.That(proof.Reason, Does.Contain("Duplicate name resolved with version 0"));
            Assert.That(AngelsNamingDestination.Allocate(source, _source, proof), Is.EqualTo(allocated));
            Assert.That(File.ReadAllBytes(occupied), Is.EqualTo(bytes));
        }

        /// <summary>Preserved numbers never cause an overlong semantic name to bypass the existing validation gate.</summary>
        [Test] public void PreservedVersionRemainsSubjectToNameBounds()
        {
            string source = Material(name: "MAT_Project_Sparks_" + new string('7', 80));
            var proof = new AngelsCodexName { Name = "MAT_" + new string('A', 40) + "_" + new string('B', 80), Reason = "Observed effect" };
            AngelsNamingDestination.Allocate(source, _source, proof);
            Assert.Throws<InvalidOperationException>(() => AngelsAssetNames.ValidateCodexName(source, CodexRules(), proof.Name));
            Assert.That(File.Exists(source), Is.True);
        }

        /// <summary>Opted-in imports retain a canonical number while Codex changes semantic segments and organization moves the asset.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest] public IEnumerator AutomaticNamingAndSortingPreserveExistingVersion()
        {
            AngelsCodexInput captured = null;
            AngelsCodexNaming.TransportForTests = (input, token) => { captured = input; return Task.FromResult(GoodReply()); };
            CreateFolder(_source + "/Incoming"); Enable(); EnableCodex();
            string source = Icon(_source + "/Incoming", "TEX_Project_RawIcon_7"), guid = AssetDatabase.AssetPathToGUID(source);
            byte[] meta = File.ReadAllBytes(source + ".meta"); yield return FinishCodex();
            string target = AssetDatabase.GUIDToAssetPath(guid);
            Assert.That(target, Is.EqualTo("Assets/_Project/Art/Textures/TEX_UserInterface_GreenTriangle_7.png"), NamingStatus());
            Assert.That(File.ReadAllBytes(target + ".meta"), Is.EqualTo(meta));
            Assert.That(captured.Prompt, Does.Contain("retain an existing canonical final numeric segment"));
        }

        /// <summary>Explicit current-assets inference retains the FX version in filename and prefab root with exact GUID metadata.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest] public IEnumerator CurrentPrefabNamingPreservesExistingVersionAndReferences()
        {
            UsePrimaryScope(); string incoming = _source + "/FX_Project_RawEffect_7.prefab";
            var instance = new GameObject("AuthoredEffect"); instance.AddComponent<ParticleSystem>(); new GameObject("Sparks").transform.SetParent(instance.transform);
            try { PrefabUtility.SaveAsPrefabAsset(instance, incoming); } finally { Object.DestroyImmediate(instance); } Track(incoming);
            string guid = AssetDatabase.AssetPathToGUID(incoming); byte[] meta = File.ReadAllBytes(incoming + ".meta");
            var child = AssetDatabase.LoadAssetAtPath<GameObject>(incoming).transform.GetChild(0);
            Assert.That(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(child, out string childGuid, out long childId), Is.True);
            IgnoreOutsideTestScope(); AngelsCodexNaming.TransportForTests = (_, __) => Task.FromResult(GoodReply("OrbWavesAndSparks", "FX", "Spirits"));
            Assert.That(AngelsAssetBatch.RenameCurrent(CodexRules(), true), Is.True); yield return FinishAssetBatch();
            string target = _source + "/FX_Spirits_OrbWavesAndSparks_7.prefab";
            Assert.That(AssetDatabase.GUIDToAssetPath(guid), Is.EqualTo(target));
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(target); Assert.That(prefab.name, Is.EqualTo("FX_Spirits_OrbWavesAndSparks_7"));
            Assert.That(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(prefab.transform.GetChild(0), out string afterGuid, out long afterId), Is.True);
            Assert.That(afterGuid, Is.EqualTo(childGuid)); Assert.That(afterId, Is.EqualTo(childId)); Assert.That(File.ReadAllBytes(target + ".meta"), Is.EqualTo(meta));
        }

        /// <summary>A valid long numbered proposal survives reload under the same reviewed policy and retains GUID metadata.</summary>
        [Test] public void BoundedNumberedProposalSurvivesReload()
        {
            var rules = CodexRules(); EnableCodex();
            string path = Material(name: "MAT_Project_RawEffect_12345"), guid = AssetDatabase.AssetPathToGUID(path);
            byte[] meta = File.ReadAllBytes(path + ".meta");
            var input = AngelsCodexNaming.Prepare(path, rules);
            var proof = AngelsCodexNaming.Complete(input, GoodReply(new string('B', 80), "MAT", new string('A', 40)), rules);
            string target = AngelsNamingDestination.Allocate(path, _source, proof);
            Assert.That(proof.Name.Length, Is.EqualTo(131)); proof.RequireCurrent(rules);
            string cache = File.ReadAllText(_cachePath);
            Assert.That(cache, Does.Contain("\"CodexNames\":[]"));
            File.WriteAllText(_cachePath, cache.Replace("\"CodexNames\":[]", "\"CodexNames\":[" + JsonUtility.ToJson(proof) + "]"));
            using (AngelsAutoSort.Attach(Geurts.GameForge.God.BrickHost.Current.Settings))
            {
                Assert.That(AngelsAutoRename.Inspect().Paused, Is.False, NamingStatus());
                AngelsAutoSort.ProcessPending();
                Assert.That(AssetDatabase.GUIDToAssetPath(guid), Is.EqualTo(target), NamingStatus());
                Assert.That(File.ReadAllBytes(target + ".meta"), Is.EqualTo(meta));
            }
        }

        /// <summary>Older automatic naming consent pauses after upgrading instead of applying the changed version-preservation policy.</summary>
        [Test] public void PreviousNamingPolicyRequiresFreshConsent()
        {
            EnableCodex(); string path = Material(name: "MAT_Project_RawEffect_7");
            string cache = File.ReadAllText(_cachePath);
            Assert.That(cache, Does.Contain("estimated_segments_v6_zero_based_versions"));
            File.WriteAllText(_cachePath, cache.Replace("estimated_segments_v6_zero_based_versions", "estimated_segments_v5_preserved_versions"));
            using (AngelsAutoSort.Attach(Geurts.GameForge.God.BrickHost.Current.Settings))
            {
                Assert.That(AngelsAutoRename.Inspect().Paused, Is.True);
                AngelsAutoSort.ProcessPending(); Assert.That(File.Exists(path), Is.True);
                Assert.That(NamingStatus(), Does.Contain("Review and enable again"));
            }
        }

        /// <summary>Filename formatting preserves documented numeric versions while rejecting arbitrary extra segments.</summary>
        [Test] public void FilenameModeRetainsDocumentedVersionNumber()
        {
            string source = Material(name: "MAT_Project_OrbWavesAndSparks_1");
            Assert.That(AngelsAutoRename.PreviewName(source, new AngelsRenameRules { Category = "Project" }), Is.EqualTo("MAT_Project_OrbWavesAndSparks_1"));
            Assert.Throws<InvalidOperationException>(() => AngelsAssetNames.ValidateCodexName(source, CodexRules(), "MAT_Project_OrbWavesAndSparks_Final"));
            Assert.Throws<InvalidOperationException>(() => AngelsAssetNames.ValidateCodexName(source, CodexRules(), "MAT_Project_OrbWavesAndSparks_1_2"));
        }

        /// <summary>Number allocation grows from zero through 125, preserving every occupied file.</summary>
        [Test] public void ZeroBasedAllocationReaches125WithoutPadding()
        {
            string source = Material(name: "raw"), stem = "MAT_Project_Sparks";
            var reserved = Enumerable.Range(0, 125).Select(number => _source + "/" + stem + "_" + number + ".mat").Concat(new[] { _source + "/" + stem + ".mat" });
            var proof = new AngelsCodexName { Name = stem, Reason = "Observed effect" };
            Assert.That(AngelsNamingDestination.Allocate(source, _source, proof, reserved), Is.EqualTo(_source + "/" + stem + "_125.mat"));
            Assert.That(File.Exists(source), Is.True);
        }
        /// <summary>Reviewed filename formatting normalizes legacy padding; proposed padded target names are rejected.</summary>
        [Test] public void LeadingZerosNormalizeOnlyDuringReviewedNaming()
        {
            string source = Material(name: "MAT_Project_Sparks_007");
            Assert.That(AngelsAutoRename.PreviewName(source, new AngelsRenameRules { Category="Project" }), Is.EqualTo("MAT_Project_Sparks_7"));
            Assert.That(File.Exists(source), Is.True, "A preview cannot rename the asset.");
            Assert.Throws<InvalidOperationException>(() => AngelsAssetNames.ValidateCodexName(source, CodexRules(), "MAT_Project_Sparks_007"));
            Assert.Throws<InvalidOperationException>(() => AngelsAssetNames.ValidateCodexName(source, CodexRules(), "MAT_Project_Sparks_00"));
        }

        /// <summary>The user's FX example receives _0 and matching prefab root while original bytes, child IDs and GUID metadata remain protected.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest] public IEnumerator DuplicateEffectPrefabKeepsMatchingRootAndReferences()
        {
            UsePrimaryScope(); string stem = "FX_Spirits_OrbWavesAndSparks";
            string original = _source + "/" + stem + ".prefab", incoming = _source + "/raw effect.prefab";
            foreach (string path in new[] { original, incoming })
            {
                var instance = new GameObject("AuthoredEffect"); instance.AddComponent<ParticleSystem>(); new GameObject("Sparks").transform.SetParent(instance.transform);
                try { PrefabUtility.SaveAsPrefabAsset(instance, path); } finally { Object.DestroyImmediate(instance); } Track(path);
            }
            byte[] originalBytes = File.ReadAllBytes(original), originalMeta = File.ReadAllBytes(original + ".meta"), meta = File.ReadAllBytes(incoming + ".meta");
            string guid = AssetDatabase.AssetPathToGUID(incoming); var child = AssetDatabase.LoadAssetAtPath<GameObject>(incoming).transform.GetChild(0);
            Assert.That(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(child, out string childGuid, out long childId), Is.True);
            IgnoreOutsideTestScope(); AngelsAutoSort.SaveIgnores(AngelsAutoSort.ReadIgnores().Concat(new[] { AssetDatabase.AssetPathToGUID(original) }).ToArray());
            AngelsCodexNaming.TransportForTests = (_, __) => Task.FromResult(GoodReply("OrbWavesAndSparks", "FX", "Spirits"));
            Assert.That(AngelsAssetBatch.RenameCurrent(CodexRules(), true), Is.True); yield return FinishAssetBatch();
            string final = _source + "/" + stem + "_0.prefab"; Assert.That(AssetDatabase.GUIDToAssetPath(guid), Is.EqualTo(final));
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(final); Assert.That(prefab.name, Is.EqualTo(stem + "_0"));
            Assert.That(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(prefab.transform.GetChild(0), out string afterGuid, out long afterId), Is.True);
            Assert.That(afterGuid, Is.EqualTo(childGuid)); Assert.That(afterId, Is.EqualTo(childId));
            Assert.That(File.ReadAllBytes(final + ".meta"), Is.EqualTo(meta)); Assert.That(File.ReadAllBytes(original), Is.EqualTo(originalBytes)); Assert.That(File.ReadAllBytes(original + ".meta"), Is.EqualTo(originalMeta));
        }
    }
}

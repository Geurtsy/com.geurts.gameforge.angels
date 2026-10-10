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
            string first = _source + "/" + stem + "_1.mat"; Material(name: stem);
            string[] reserved = Array.Empty<string>();
            if (kind == "asset") Material(name: stem + "_1");
            if (kind == "meta") File.WriteAllText(first + ".meta", "protected orphan metadata");
            if (kind == "folder") CreateFolder(first);
            if (kind == "reserved") reserved = new[] { first.ToUpperInvariant() };
            try
            {
                var proof = new AngelsCodexName { Name = stem, Reason = "Observed effect", Guid = AssetDatabase.AssetPathToGUID(source) };
                Assert.That(AngelsNamingDestination.Allocate(source, _source, proof, reserved), Is.EqualTo(_source + "/" + stem + "_2.mat"));
                Assert.That(proof.Name, Is.EqualTo(stem + "_2")); Assert.That(File.Exists(source), Is.True); Assert.That(File.Exists(target), Is.True);
                if (kind == "meta") Assert.That(File.ReadAllText(first + ".meta"), Is.EqualTo("protected orphan metadata"));
            }
            finally { if (kind == "meta") File.Delete(first + ".meta"); }
        }

        /// <summary>Allocation never strips meaningful digits or nests an earlier allocated version after destination drift.</summary>
        [Test] public void DuplicateAllocationPreservesDescriptionDigitsAndAvoidsNestedNumbers()
        {
            string source = Material(name: "raw"); Material(name: "MAT_Project_Sparks2D"); Material(name: "MAT_Project_Sparks2D_1");
            var proof = new AngelsCodexName { Name = "MAT_Project_Sparks2D_1", Reason = "Observed effect" };
            Assert.That(AngelsNamingDestination.Allocate(source, _source, proof), Is.EqualTo(_source + "/MAT_Project_Sparks2D_2.mat"));
        }

        /// <summary>A maximum-length semantic description remains intact when a numeric segment is required.</summary>
        [Test] public void DuplicateAllocationRetainsEntireBoundedDescription()
        {
            string source = Material(name: "raw"), stem = "MAT_Project_" + new string('A', 80); Material(name: stem);
            var proof = new AngelsCodexName { Name = stem, Reason = "Observed effect" };
            AngelsNamingDestination.Allocate(source, _source, proof);
            Assert.That(proof.Name, Is.EqualTo(stem + "_1")); Assert.DoesNotThrow(() => AngelsAssetNames.ValidateCodexName(source, CodexRules(), proof.Name));
        }

        /// <summary>Numbered source names survive repeat inference even if the original unsuffixed member was deleted.</summary>
        [Test] public void DuplicateAllocationRetainsAnExistingNumberedIdentity()
        {
            string source = Material(name: "MAT_Project_OrbWavesAndSparks_7");
            var proof = new AngelsCodexName { Name = "MAT_Project_OrbWavesAndSparks", Reason = "Observed effect" };
            Assert.That(AngelsNamingDestination.Allocate(source, _source, proof), Is.EqualTo(source));
            Assert.That(proof.Name, Is.EqualTo("MAT_Project_OrbWavesAndSparks_7"));
        }

        /// <summary>Filename formatting preserves documented numeric versions while rejecting arbitrary extra segments.</summary>
        [Test] public void FilenameModeRetainsDocumentedVersionNumber()
        {
            string source = Material(name: "MAT_Project_OrbWavesAndSparks_1");
            Assert.That(AngelsAutoRename.PreviewName(source, new AngelsRenameRules { Category = "Project" }), Is.EqualTo("MAT_Project_OrbWavesAndSparks_1"));
            Assert.Throws<InvalidOperationException>(() => AngelsAssetNames.ValidateCodexName(source, CodexRules(), "MAT_Project_OrbWavesAndSparks_Final"));
            Assert.Throws<InvalidOperationException>(() => AngelsAssetNames.ValidateCodexName(source, CodexRules(), "MAT_Project_OrbWavesAndSparks_1_2"));
        }

        /// <summary>The user's FX example receives _1 and matching prefab root while original bytes, child IDs and GUID metadata remain protected.</summary>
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
            string final = _source + "/" + stem + "_1.prefab"; Assert.That(AssetDatabase.GUIDToAssetPath(guid), Is.EqualTo(final));
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(final); Assert.That(prefab.name, Is.EqualTo(stem + "_1"));
            Assert.That(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(prefab.transform.GetChild(0), out string afterGuid, out long afterId), Is.True);
            Assert.That(afterGuid, Is.EqualTo(childGuid)); Assert.That(afterId, Is.EqualTo(childId));
            Assert.That(File.ReadAllBytes(final + ".meta"), Is.EqualTo(meta)); Assert.That(File.ReadAllBytes(original), Is.EqualTo(originalBytes)); Assert.That(File.ReadAllBytes(original + ".meta"), Is.EqualTo(originalMeta));
        }
    }
}

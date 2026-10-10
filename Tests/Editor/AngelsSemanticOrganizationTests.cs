// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Geurts.GameForge.Angels.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Geurts.GameForge.Angels.Tests
{
    public sealed partial class AngelsAutoSortTests
    {
        /// <summary>Vendor-origin folder descendants remain unrenamed after moving into the scope and reimporting.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest] public IEnumerator IncomingVendorFolderAndReimportsStayPreserved()
        {
            string outside = "Assets/Plugins/AngelsVendor_" + _suffix; CreateFolder(outside); Track(outside);
            string path = Material(outside), guid = AssetDatabase.AssetPathToGUID(path); byte[] asset = File.ReadAllBytes(path), meta = File.ReadAllBytes(path + ".meta");
            int calls = 0; AngelsCodexNaming.TransportForTests = (_, __) => { calls++; return Task.FromResult(GoodReply("VendorMaterial", "MAT", "Environment")); };
            EnableCodex(); string incoming = _source + "/IncomingPack";
            Assert.That(AssetDatabase.MoveAsset(outside, incoming), Is.Empty);
            string moved = incoming + "/" + Path.GetFileName(path);
            // Import batches may report the folder move alongside imported descendants.
            AngelsAutoSort.ObserveImports(new[] { moved }, new[] { incoming }, new[] { outside });
            AssetDatabase.ImportAsset(moved, ImportAssetOptions.ForceUpdate); yield return FinishCodex();
            Assert.That(calls, Is.Zero); Assert.That(AssetDatabase.GUIDToAssetPath(guid), Is.EqualTo(moved));
            Assert.That(File.ReadAllBytes(moved), Is.EqualTo(asset)); Assert.That(File.ReadAllBytes(moved + ".meta"), Is.EqualTo(meta));
        }

        /// <summary>Codex controls all semantic segments, not the legacy category/purpose hints, and routes artwork appropriately.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest] public IEnumerator CodexClassifiesImageWithoutLegacyPurpose()
        {
            CreateFolder("Assets/_Project/Art/Concept"); var rules = CodexRules(); rules.Category = ""; rules.Images = ANGELS_IMAGE_PURPOSE.SKIP;
            AngelsCodexNaming.TransportForTests = (_, __) => Task.FromResult(GoodReply("DoorStudy" + _suffix, "IMG", "ConceptArt"));
            Assert.That(AngelsAutoSort.EnableOrganization(_source, true, rules, true, true), Is.True);
            string source = Icon(), guid = AssetDatabase.AssetPathToGUID(source); byte[] meta = File.ReadAllBytes(source + ".meta");
            yield return FinishCodex();
            string target = "Assets/_Project/Art/Concept/IMG_ConceptArt_DoorStudy" + _suffix + ".png";
            Assert.That(AssetDatabase.GUIDToAssetPath(guid), Is.EqualTo(target), NamingStatus()); Assert.That(File.ReadAllBytes(target + ".meta"), Is.EqualTo(meta));
            AngelsAutoSort.ProcessPending(); Assert.That(AngelsAutoRename.Inspect().Pending, Is.Zero);
        }

        /// <summary>An incoming moved folder supplies audio descendants even with Skip hints, preserves identity and uses metadata without pretending to listen.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest] public IEnumerator IncomingFolderAudioIsNamedAndSortedOnce()
        {
            string outside = "Assets/IncomingAudio_" + _suffix; CreateFolder(outside); Track(outside);
            string source = outside + "/forest ambience.wav";
            using (var stream = File.Create(source)) using (var writer = new BinaryWriter(stream))
            {
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); writer.Write(1636); writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
                writer.Write(16); writer.Write((short)1); writer.Write((short)1); writer.Write(8000); writer.Write(16000); writer.Write((short)2); writer.Write((short)16);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("data")); writer.Write(1600); writer.Write(new byte[1600]);
            }
            AssetDatabase.ImportAsset(source); Track(source); string guid = AssetDatabase.AssetPathToGUID(source); byte[] meta = File.ReadAllBytes(source + ".meta");
            CreateFolder("Assets/_Project/Audio/Ambience"); var rules = CodexRules(); rules.Audio = ANGELS_AUDIO_PURPOSE.SKIP;
            int calls = 0; AngelsCodexInput evidence = null;
            AngelsCodexNaming.TransportForTests = (input, _) => { calls++; evidence = input; return Task.FromResult(GoodReply("ForestNight" + _suffix, "AMB", "Environment")); };
            Assert.That(AngelsAutoSort.EnableOrganization(_source, true, rules, true, true), Is.True);
            Assert.That(AssetDatabase.MoveAsset(outside, _source + "/IncomingAudio"), Is.Empty); yield return FinishCodex();
            string target = "Assets/_Project/Audio/Ambience/AMB_Environment_ForestNight" + _suffix + ".wav";
            Assert.That(AssetDatabase.GUIDToAssetPath(guid), Is.EqualTo(target), NamingStatus()); Assert.That(File.ReadAllBytes(target + ".meta"), Is.EqualTo(meta));
            Assert.That(evidence.Preview, Is.Null); Assert.That(evidence.Prompt, Does.Contain("sample rate: 8000").And.Contain("NOT been listened"));
            AssetDatabase.ImportAsset(target, ImportAssetOptions.ForceUpdate); AngelsAutoSort.ProcessPending(); Assert.That(calls, Is.EqualTo(1));
        }

        /// <summary>Known baseline identities become eligible only when later moved outside and back into the approved scope.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest] public IEnumerator KnownGuidIncomingMoveIsReclassified()
        {
            string source = Icon(), guid = AssetDatabase.AssetPathToGUID(source); int calls = 0;
            AngelsCodexNaming.TransportForTests = (_, __) => { calls++; return Task.FromResult(GoodReply()); };
            EnableCodex(); AssetDatabase.ImportAsset(source, ImportAssetOptions.ForceUpdate); Assert.That(calls, Is.Zero);
            string outside = "Assets/IncomingIcon_" + _suffix + ".png";
            Assert.That(AssetDatabase.MoveAsset(source, outside), Is.Empty); Assert.That(AssetDatabase.MoveAsset(outside, source), Is.Empty);
            yield return FinishCodex(); Assert.That(calls, Is.EqualTo(1)); Assert.That(AssetDatabase.GUIDToAssetPath(guid), Does.Contain("TEX_UserInterface_GreenTriangle"));
        }

        /// <summary>Prefab rename/root matching preserves authored child file IDs and scene object references through the combined move.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest] public IEnumerator CodexPrefabRootRetainsChildReferences()
        {
            string source = _source + "/door assembly.prefab"; var authored = new GameObject("door assembly"); new GameObject("DoorHandle").transform.SetParent(authored.transform);
            try { PrefabUtility.SaveAsPrefabAsset(authored, source); } finally { Object.DestroyImmediate(authored); }
            Track(source); string guid = AssetDatabase.AssetPathToGUID(source); byte[] meta = File.ReadAllBytes(source + ".meta");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(source); var child = prefab.transform.GetChild(0);
            Assert.That(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(child, out string childGuid, out long childId), Is.True);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab); EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), _scene);
            AngelsCodexNaming.TransportForTests = (_, __) => Task.FromResult(GoodReply("UsableDoor" + _suffix, "OBJ", "Environment"));
            Assert.That(AngelsAutoSort.EnableOrganization(_source, true, CodexRules(), true, true), Is.True);
            // First-party prefab is baseline until an explicit incoming move occurs.
            string outside = "Assets/IncomingDoor_" + _suffix + ".prefab"; Assert.That(AssetDatabase.MoveAsset(source, outside), Is.Empty); Assert.That(AssetDatabase.MoveAsset(outside, source), Is.Empty);
            yield return FinishCodex();
            string target = "Assets/_Project/Prefabs/OBJ_Environment_UsableDoor" + _suffix + ".prefab";
            Assert.That(AssetDatabase.GUIDToAssetPath(guid), Is.EqualTo(target), NamingStatus()); Assert.That(File.ReadAllBytes(target + ".meta"), Is.EqualTo(meta));
            prefab = AssetDatabase.LoadAssetAtPath<GameObject>(target); Assert.That(prefab.name, Is.EqualTo(Path.GetFileNameWithoutExtension(target)));
            Assert.That(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(prefab.transform.GetChild(0), out string afterGuid, out long afterId), Is.True);
            Assert.That(afterGuid, Is.EqualTo(childGuid)); Assert.That(afterId, Is.EqualTo(childId));
            Assert.That(PrefabUtility.GetCorrespondingObjectFromSource(instance.transform.GetChild(0)), Is.EqualTo(prefab.transform.GetChild(0)));
        }

        /// <summary>Independently authored scenes and JSON enter naming; their serialized contents are not executed or rewritten.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest] public IEnumerator CodexSceneAndStructuredDataRetainBytes()
        {
            string data = _source + "/weapon stats.json"; File.WriteAllText(data, "{\"Weapon\":\"Laser\",\"Damage\":25}"); AssetDatabase.ImportAsset(data); Track(data);
            string scene = _source + "/battle area.unity"; var created = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            Assert.That(EditorSceneManager.SaveScene(created, scene), Is.True); EditorSceneManager.CloseScene(created, true); Track(scene);
            string dataGuid = AssetDatabase.AssetPathToGUID(data), sceneGuid = AssetDatabase.AssetPathToGUID(scene); byte[] dataBytes = File.ReadAllBytes(data), sceneBytes = File.ReadAllBytes(scene);
            CreateFolder("Assets/_Project/Scenes/Gameplay"); CreateFolder("Assets/_Project/Data/Tables");
            AngelsCodexNaming.TransportForTests = (input, _) => Task.FromResult(input.Evidence.Source.EndsWith(".unity") ? GoodReply("BattleArea" + _suffix, "SCN", "Gameplay") : GoodReply("WeaponStats" + _suffix, "JSON", "Balancing"));
            Assert.That(AngelsAutoSort.EnableOrganization(_source, true, CodexRules(), true, true), Is.True);
            foreach (string path in new[] { data, scene }) { string temp = "Assets/Incoming_" + _suffix + Path.GetExtension(path); Assert.That(AssetDatabase.MoveAsset(path, temp), Is.Empty); Assert.That(AssetDatabase.MoveAsset(temp, path), Is.Empty); }
            yield return FinishCodex();
            Assert.That(AssetDatabase.GUIDToAssetPath(dataGuid), Does.Contain("JSON_Balancing_WeaponStats")); Assert.That(AssetDatabase.GUIDToAssetPath(sceneGuid), Does.Contain("SCN_Gameplay_BattleArea"), NamingStatus());
            Assert.That(File.ReadAllBytes(AssetDatabase.GUIDToAssetPath(dataGuid)), Is.EqualTo(dataBytes)); Assert.That(File.ReadAllBytes(AssetDatabase.GUIDToAssetPath(sceneGuid)), Is.EqualTo(sceneBytes));
        }
    }
}

// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Geurts.GameForge.Angels.Editor;
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Geurts.GameForge.Angels.Tests
{
    /// <summary>Isolated import/lifecycle, preserving moves, saved consent and no-code control regressions for automatic asset organization.</summary>
    public sealed partial class AngelsAutoSortTests
    {
        private string _source, _scene, _suffix, _settingsPath, _cachePath;
        private byte[] _oldSettings, _oldCache;
        private SceneSetup[] _scenes;
        private readonly List<string> _guids = new List<string>();

        /// <summary>Creates only disposable fixture content and retains prior settings, import cache and scene setup.</summary>
        [SetUp]
        public void Setup()
        {
            AngelsCodexNaming.TransportForTests = null;
            string root = Path.GetDirectoryName(Application.dataPath);
            _settingsPath = Path.Combine(root, "ProjectSettings/GeurtsGameForge/com.geurts.gameforge.angels.json");
            _cachePath = Path.Combine(root, "Library/GeurtsGameForge/AngelsAutoSort.json");
            _oldSettings = File.Exists(_settingsPath) ? File.ReadAllBytes(_settingsPath) : null;
            _oldCache = File.Exists(_cachePath) ? File.ReadAllBytes(_cachePath) : null;
            BrickHost.Initialize(); AngelsAutoSort.Disable(); AngelsAutoRename.Disable();
            Assert.That(AngelsOperations.UnavailableReason, Is.Null);
            _suffix = Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant();
            _source = "Assets/AngelsAutoSort_" + _suffix;
            _scene = _source + "/SCN_AutoSort_Fixture.unity";
            AssetDatabase.CreateFolder("Assets", Path.GetFileName(_source));
            foreach (string folder in new[] { "Assets/_Project/Materials", "Assets/_Project/Art/Textures", "Assets/_Project/Art/Sprites", "Assets/_Project/Audio", "Assets/_Project/Art/Animations", "Assets/_Project/Prefabs" }) CreateFolder(folder);
            _scenes = EditorSceneManager.GetSceneManagerSetup();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Assert.That(EditorSceneManager.SaveScene(scene, _scene), Is.True);
            AngelsConfirmation.OpenedForTests = Accept;
        }

        /// <summary>Removes only fixture identities and restores earlier settings, cache and loaded scene setup.</summary>
        [TearDown]
        public void Cleanup()
        {
            AngelsCodexNaming.TransportForTests = null;
            AngelsConfirmation.OpenedForTests = null; AngelsAssetMoves.CancelProgress = null;
            AngelsAutoSort.Disable(); AngelsAutoRename.Disable();
            if (_scenes != null && _scenes.Any(scene => scene.isLoaded && scene.isActive && !string.IsNullOrEmpty(scene.path))) EditorSceneManager.RestoreSceneManagerSetup(_scenes);
            else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            foreach (string guid in _guids) { string path = AssetDatabase.GUIDToAssetPath(guid); if (!string.IsNullOrEmpty(path)) AssetDatabase.DeleteAsset(path); }
            _guids.Clear(); if (!string.IsNullOrEmpty(_source)) AssetDatabase.DeleteAsset(_source);
            AngelsAssetBatch.Cancel(); CleanupNamingContext();
            Restore(_settingsPath, _oldSettings); Restore(_cachePath, _oldCache); BrickHost.Initialize();
        }
        /// <summary>Restores the original fixture file bytes or removes a file created by the test.</summary>
        private static void Restore(string path, byte[] bytes) { if (bytes != null) File.WriteAllBytes(path, bytes); else if (File.Exists(path)) File.Delete(path); }
        /// <summary>Creates an owned test folder after ensuring its parent exists.</summary>
        private static void CreateFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = path.Substring(0, path.LastIndexOf('/')); CreateFolder(parent);
            Assert.That(AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder(parent, Path.GetFileName(path))), Is.EqualTo(path));
        }
        /// <summary>Accepts and dismisses the owner confirmation through the fixture hook.</summary>
        private static void Accept(AngelsConfirmation window) { typeof(AngelsConfirmation).GetField("_confirmed", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(window, true); window.DismissForTests(); }
        /// <summary>Creates a disposable material in the selected fixture directory and tracks its GUID.</summary>
        private string Material(string directory = null, string name = null)
        {
            string path = (directory ?? _source) + "/" + (name ?? "MAT_AutoSort_" + _suffix) + ".mat";
            AssetDatabase.CreateAsset(new Material(Shader.Find("Hidden/InternalErrorShader")), path); AssetDatabase.SaveAssets(); Track(path); return path;
        }
        /// <summary>Records the imported GUID for cleanup even if the asset moves.</summary>
        private void Track(string path) { string guid = AssetDatabase.AssetPathToGUID(path); Assert.That(guid, Has.Length.EqualTo(32)); _guids.Add(guid); }
        /// <summary>Enables reviewed automatic sorting for the fixture scope.</summary>
        private void Enable(bool recursive = true) => Assert.That(AngelsAutoSort.Enable(_source, recursive, true, true), Is.True);

        /// <summary>Imports remain unchanged while the saved policy is off.</summary>
        [Test] public void OffByDefaultDoesNotMoveOrQueueImports()
        {
            string path = Material(); AngelsAutoSort.ProcessPending();
            Assert.That(AngelsAutoSort.Inspect().Settings.Enabled, Is.False); Assert.That(AngelsAutoSort.Inspect().Pending, Is.Zero); Assert.That(File.Exists(path), Is.True);
        }
        /// <summary>Missing acknowledgements and cancelled review leave configuration and assets unchanged.</summary>
        [Test] public void EnableRequiresBothAcknowledgementsAndCancelDefaultsToOff()
        {
            Assert.Throws<InvalidOperationException>(() => AngelsAutoSort.Enable(_source, true, false, true));
            Assert.Throws<InvalidOperationException>(() => AngelsAutoSort.Enable(_source, true, true, false));
            AngelsConfirmation.OpenedForTests = window => window.DismissForTests();
            Assert.That(AngelsAutoSort.Enable(_source, true, true, true), Is.False); Assert.That(AngelsAutoSort.Inspect().Settings.Enabled, Is.False);
        }
        /// <summary>Root, vendor and special folders cannot acquire automatic import consent.</summary>
        /// <param name="scope">Caller-supplied string input selecting the scope for this operation.</param>
        [TestCase("Assets")]
        [TestCase("Assets/Plugins")]
        [TestCase("Assets/_ThirdParty")]
        [TestCase("Assets/_Generated")]
        [TestCase("Assets/_Addressables")]
        [TestCase("Assets/_Project/Scripts")]
        [TestCase("Assets/../Packages")]
        public void UnsafeScopeIsRejected(string scope) => Assert.Throws<InvalidOperationException>(() => AngelsAutoSort.Enable(scope, true, true, true));

        /// <summary>The enablement baseline protects old assets and later reimports from being reorganized.</summary>
        [Test] public void ExistingAssetAndReimportStayInPlace()
        {
            string path = Material(); Enable(); AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate); AngelsAutoSort.ProcessPending();
            Assert.That(File.Exists(path), Is.True); Assert.That(AngelsAutoSort.Inspect().Pending, Is.Zero);
        }
        /// <summary>The real postprocessor and deferred Editor scheduler move a new material with exact metadata retained.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest] public IEnumerator NewImportAutomaticallyMovesAndRetainsGuidAndMeta()
        {
            Enable(); AngelsConfirmation.OpenedForTests = _ => Assert.Fail("Automatic imports must reuse saved consent without another modal review.");
            AngelsAssetMoves.CancelProgress = (_, __, ___) => throw new InvalidOperationException("Automatic work must not show progress UI.");
            string path = Material(); string guid = AssetDatabase.AssetPathToGUID(path); byte[] meta = File.ReadAllBytes(path + ".meta");
            Assert.That(AngelsAutoSort.Inspect().Pending, Is.EqualTo(1), "Real Unity import callback must queue the new identity.");
            double limit = EditorApplication.timeSinceStartup + 10;
            while (AssetDatabase.GUIDToAssetPath(guid) == path && EditorApplication.timeSinceStartup < limit) yield return null;
            string target = "Assets/_Project/Materials/" + Path.GetFileName(path);
            Assert.That(AssetDatabase.GUIDToAssetPath(guid), Is.EqualTo(target), AngelsAutoSort.Inspect().Detail);
            Assert.That(File.ReadAllBytes(target + ".meta"), Is.EqualTo(meta)); Assert.That(File.Exists(path), Is.False);
            AssetDatabase.ImportAsset(target, ImportAssetOptions.ForceUpdate); AngelsAutoSort.ProcessPending();
            Assert.That(AssetDatabase.GUIDToAssetPath(guid), Is.EqualTo(target)); Assert.That(AngelsAutoSort.Inspect().Pending, Is.Zero);
        }
        /// <summary>Copied import policy and history resume after the owner lifecycle restarts without scanning/reorganizing old content.</summary>
        [Test] public void SavedPolicyAndKnownIdentitiesSurviveLifecycleRestart()
        {
            string old = Material(name: "MAT_AutoSortOld_" + _suffix); Enable();
            using (AngelsAutoSort.Attach(BrickHost.Current.Settings))
            {
                Assert.That(AngelsAutoSort.Inspect().Active, Is.True, AngelsAutoSort.Inspect().Detail);
                AssetDatabase.ImportAsset(old, ImportAssetOptions.ForceUpdate); string fresh = Material(); AngelsAutoSort.ProcessPending();
                Assert.That(File.Exists(old), Is.True); Assert.That(File.Exists(fresh), Is.False); Assert.That(AngelsAutoSort.Inspect().Paused, Is.False);
            }
        }
        /// <summary>A pending import is persisted and processed once after an owner restart.</summary>
        [Test] public void PendingImportsSurviveReloadAndDoNotLoop()
        {
            Enable(); string path = Material(); string guid = AssetDatabase.AssetPathToGUID(path);
            using (AngelsAutoSort.Attach(BrickHost.Current.Settings))
            {
                Assert.That(AngelsAutoSort.Inspect().Pending, Is.EqualTo(1)); AngelsAutoSort.ProcessPending();
                Assert.That(AssetDatabase.GUIDToAssetPath(guid), Is.EqualTo("Assets/_Project/Materials/" + Path.GetFileName(path)));
                Assert.That(AngelsAutoSort.Inspect().Pending, Is.Zero); AngelsAutoSort.ProcessPending(); Assert.That(AngelsAutoSort.Inspect().Paused, Is.False);
            }
        }
        /// <summary>Disabling drops pending imports, and a later enablement treats them as existing.</summary>
        [Test] public void DisableDropsQueueAndReenableDoesNotCatchUp()
        {
            Enable(); string path = Material(); AngelsAutoSort.Disable(); AngelsAutoSort.ProcessPending(); Enable();
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate); AngelsAutoSort.ProcessPending();
            Assert.That(File.Exists(path), Is.True); Assert.That(AngelsAutoSort.Inspect().Pending, Is.Zero);
        }
        /// <summary>Direct-only source scope excludes assets in deeper children.</summary>
        [Test] public void SubfolderOptionControlsImportScope()
        {
            string child = _source + "/Art"; CreateFolder(child); Enable(false);
            string nested = Material(child, "MAT_AutoSortNested_" + _suffix); string direct = Material(); AngelsAutoSort.ProcessPending();
            Assert.That(File.Exists(nested), Is.True); Assert.That(File.Exists(direct), Is.False);
        }
        /// <summary>Known protected descendants remain untouched even inside an explicitly first-party source scope.</summary>
        /// <param name="folder">Caller-supplied string input selecting the folder for this operation.</param>
        [TestCase("_ThirdParty")]
        [TestCase("_Generated")]
        [TestCase("_Addressables")]
        [TestCase("Plugins")]
        [TestCase("Resources")]
        [TestCase("StreamingAssets")]
        [TestCase("Editor")]
        public void ProtectedDescendantsAreSkipped(string folder)
        {
            CreateFolder(_source + "/" + folder); Enable(); string path = Material(_source + "/" + folder);
            AngelsAutoSort.ProcessPending(); Assert.That(File.Exists(path), Is.True); Assert.That(AngelsAutoSort.Inspect().RecentResults.Any(result => result.Contains("protected")), Is.True, Status());
        }
        /// <summary>Multiple new assets with the same proposed destination are all skipped, without choosing or renaming a winner.</summary>
        [Test] public void SameNameNewImportsAreAllSkipped()
        {
            CreateFolder(_source + "/A"); CreateFolder(_source + "/B"); Enable();
            string one = Material(_source + "/A"), two = Material(_source + "/B"); AngelsAutoSort.ProcessPending();
            Assert.That(File.Exists(one) && File.Exists(two), Is.True); Assert.That(AngelsAutoSort.Inspect().RecentResults.Count(result => result.Contains("collide")), Is.EqualTo(2));
        }

        /// <summary>Settles both colliding sources together even when their ordinal positions span separate batches.</summary>
        [Test] public void DuplicatesAcrossBatchBoundaryNeverSelectAWinner()
        {
            string firstFolder = _source + "/A", middleFolder = _source + "/Middle", lastFolder = _source + "/Z";
            CreateFolder(firstFolder); CreateFolder(middleFolder); CreateFolder(lastFolder);
            Enable();
            string first = Material(firstFolder), last = Material(lastFolder);
            string firstGuid = AssetDatabase.AssetPathToGUID(first), lastGuid = AssetDatabase.AssetPathToGUID(last);
            for (int index = 0; index < 31; index++) Material(middleFolder, "MAT_AutoSort_" + _suffix + "_" + index.ToString("D2"));

            Assert.That(AngelsAutoSort.Inspect().Pending, Is.EqualTo(33));
            AngelsAutoSort.ProcessPending();
            AngelsAutoSort.ProcessPending();

            Assert.That(AngelsAutoSort.Inspect().Pending, Is.Zero, Status());
            Assert.That(AssetDatabase.GUIDToAssetPath(firstGuid), Is.EqualTo(first));
            Assert.That(AssetDatabase.GUIDToAssetPath(lastGuid), Is.EqualTo(last));
            Assert.That(AngelsAutoSort.Inspect().RecentResults.Count(result => result.Contains("collide")), Is.EqualTo(2));
        }
        /// <summary>Occupied destinations are preserved byte-for-byte and the new source remains in place.</summary>
        [Test] public void OccupiedDestinationIsNeverOverwritten()
        {
            string target = Material("Assets/_Project/Materials"); byte[] before = File.ReadAllBytes(target); Enable(); string source = Material();
            AngelsAutoSort.ProcessPending(); Assert.That(File.ReadAllBytes(target), Is.EqualTo(before)); Assert.That(File.Exists(source), Is.True);
            Assert.That(AngelsAutoSort.Inspect().RecentResults.Any(result => result.Contains("occupied")), Is.True, Status());
        }
        /// <summary>Incoming user moves are processed through the same deferred sorting pipeline.</summary>
        [Test] public void UserMoveIntoSourceIsQueued()
        {
            string old = Material("Assets/_Project/Materials"); Enable(); string target = _source + "/" + Path.GetFileName(old);
            Assert.That(AssetDatabase.MoveAsset(old, target), Is.Empty); AngelsAutoSort.ProcessPending(); Assert.That(File.Exists(old), Is.True); Assert.That(File.Exists(target), Is.False);
        }
        /// <summary>Missing import history pauses safely rather than treating all existing assets as new.</summary>
        /// <param name="malformed">Caller-supplied bool input selecting the malformed for this operation.</param>
        [TestCase(false)]
        [TestCase(true)]
        public void MissingOrMalformedHistoryPausesWithoutSortingReimports(bool malformed)
        {
            string old = Material(); Enable();
            if (malformed) File.WriteAllText(_cachePath, "{\"PolicyVersion\":\"1\",\"Known\":["); else File.Delete(_cachePath);
            using (AngelsAutoSort.Attach(BrickHost.Current.Settings))
            {
                Assert.That(AngelsAutoSort.Inspect().Paused, Is.True); AssetDatabase.ImportAsset(old, ImportAssetOptions.ForceUpdate); AngelsAutoSort.ProcessPending(); Assert.That(File.Exists(old), Is.True);
            }
        }
        /// <summary>A replaced source directory cannot reuse another directory's saved automatic consent.</summary>
        [Test] public void ReplacedSourceIdentityPausesBeforeMoving()
        {
            Enable(); string retained = _source + "_Retained";
            Assert.That(AssetDatabase.MoveAsset(_source, retained), Is.Empty);
            try
            {
                CreateFolder(_source); string path = Material(); AngelsAutoSort.ProcessPending();
                Assert.That(File.Exists(path), Is.True); Assert.That(AngelsAutoSort.Inspect().Paused, Is.True); Assert.That(AngelsAutoSort.Inspect().Detail, Does.Contain("source identity"));
            }
            finally { AssetDatabase.DeleteAsset(_source); Assert.That(AssetDatabase.MoveAsset(retained, _source), Is.Empty); }
        }
        /// <summary>Disabling the owner stops imports and requires a fresh review before it can resume after an observation gap.</summary>
        [Test] public void OwnerDisableCannotTurnLaterReimportsIntoNewAssets()
        {
            Enable(); var registry = BrickHost.Current; registry.SetEnabled(AngelsOperations.PackageId, false);
            Assert.That(AngelsAutoSort.Inspect().Active, Is.False); string path = Material(); AngelsAutoSort.ProcessPending(); Assert.That(File.Exists(path), Is.True);
            registry.SetEnabled(AngelsOperations.PackageId, true); AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate); AngelsAutoSort.ProcessPending();
            Assert.That(AngelsAutoSort.Inspect().Paused, Is.True); Assert.That(File.Exists(path), Is.True);
            Enable(); AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate); AngelsAutoSort.ProcessPending(); Assert.That(File.Exists(path), Is.True);
        }
        /// <summary>Changed guidance invalidates saved automatic consent before any asset moves.</summary>
        [Test] public void GuidanceDriftPausesNewImports()
        {
            Enable(); string path = Material(); string guidance = Path.Combine(Path.GetDirectoryName(Application.dataPath), "GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md"); byte[] bytes = File.ReadAllBytes(guidance);
            try { File.AppendAllText(guidance, "\r\n"); AngelsAutoSort.ProcessPending(); Assert.That(File.Exists(path), Is.True); Assert.That(AngelsAutoSort.Inspect().Paused, Is.True); }
            finally { File.WriteAllBytes(guidance, bytes); }
        }
        /// <summary>Dirty scenes pause the batch with an actionable outcome and no claim of rollback.</summary>
        [Test] public void DirtyScenePausesBeforeMoving()
        {
            Enable(); string path = Material(); EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene()); AngelsAutoSort.ProcessPending();
            Assert.That(File.Exists(path), Is.True); Assert.That(AngelsAutoSort.Inspect().Paused, Is.True); Assert.That(AngelsAutoSort.Inspect().Detail, Does.Contain("dirty/untitled"));
        }
        /// <summary>Sprite import settings select the sprite folder instead of the general texture folder.</summary>
        [Test] public void SpriteImporterUsesSpritesDestination()
        {
            Enable(); string path = _source + "/SPR_AutoSort_" + _suffix + ".png";
            var pixels = new Texture2D(2, 2); File.WriteAllBytes(path, pixels.EncodeToPNG()); Object.DestroyImmediate(pixels);
            AssetDatabase.ImportAsset(path); Track(path); var importer = (TextureImporter)AssetImporter.GetAtPath(path); importer.textureType = TextureImporterType.Sprite; importer.SaveAndReimport();
            string guid = AssetDatabase.AssetPathToGUID(path); AngelsAutoSort.ProcessPending(); Assert.That(AssetDatabase.GUIDToAssetPath(guid), Is.EqualTo("Assets/_Project/Art/Sprites/" + Path.GetFileName(path)), Status());
        }
        /// <summary>Material and prefab moves preserve a real serialized dependency through both asset moves.</summary>
        [Test] public void PrefabReferenceStillResolvesAfterAutomaticMoves()
        {
            Enable(); string material = Material(); var instance = GameObject.CreatePrimitive(PrimitiveType.Cube); instance.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(material);
            string prefab = _source + "/PROP_AutoSort_" + _suffix + ".prefab"; PrefabUtility.SaveAsPrefabAsset(instance, prefab); Object.DestroyImmediate(instance); Track(prefab);
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), _scene); AssetDatabase.SaveAssets();
            string materialGuid = AssetDatabase.AssetPathToGUID(material), prefabGuid = AssetDatabase.AssetPathToGUID(prefab); AngelsAutoSort.ProcessPending();
            var saved = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(prefabGuid));
            Assert.That(AssetDatabase.GetAssetPath(saved.GetComponent<Renderer>().sharedMaterial), Is.EqualTo(AssetDatabase.GUIDToAssetPath(materialGuid)));
            Assert.That(AssetDatabase.GUIDToAssetPath(materialGuid), Does.StartWith("Assets/_Project/Materials/")); Assert.That(AssetDatabase.GUIDToAssetPath(prefabGuid), Does.StartWith("Assets/_Project/Prefabs/"));
        }
        /// <summary>The supported owner operation uses the same confirmation and saved configuration as the window.</summary>
        [Test] public void SupportedOperationConfiguresAndDisablesPolicy()
        {
            var input = new AngelsAutoSortRequest { Enabled = true, SourceFolder = _source, FirstPartyConfirmed = true, PathReferencesReviewed = true };
            var request = new ForgeOperationRequest(AngelsOperations.PackageId, "configure_auto_sort", payload: input);
            Assert.That(ForgeOperations.Execute(request).Status, Is.EqualTo(FORGE_OPERATION_STATUS.SUCCEEDED)); Assert.That(AngelsAutoSort.Inspect().Settings.Enabled, Is.True);
            input.Enabled = false; Assert.That(ForgeOperations.Execute(request).Status, Is.EqualTo(FORGE_OPERATION_STATUS.SUCCEEDED)); Assert.That(AngelsAutoSort.Inspect().Settings.Enabled, Is.False);
        }
        /// <summary>Editor controls expose local Help, acknowledgements and enable/disable actions without editing source or configuration files.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest] public IEnumerator NoCodeControlsConfigureSameImportPolicy()
        {
            var window = ScriptableObject.CreateInstance<AngelsWindow>();
            try
            {
                window.Show(); yield return null;
                typeof(AngelsWindow).GetField("_tool", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(window, 1); window.CreateGUI();
                var root = window.rootVisualElement; Assert.That(root.Q<Foldout>("angels-tool-help"), Is.Not.Null);
                foreach (int width in new[] { 900, 540 })
                {
                    window.position = new Rect(40, 40, width, 760);
                    root.Q<ScrollView>().scrollOffset = Vector2.zero;
                    for (int frame = 0; frame < 20; frame++) { window.Repaint(); yield return null; }
                    foreach (string name in new[] { "angels_auto_sort_folder", "angels_auto_sort_enable", "angels_auto_sort_disable", "angels_auto_sort_first_party", "angels_auto_sort_path_review" })
                    {
                        var control = root.Q(name); Assert.That(control.worldBound.width, Is.GreaterThan(0), name);
                        Assert.That(control.worldBound.xMin, Is.GreaterThanOrEqualTo(0), name); Assert.That(control.worldBound.xMax, Is.LessThanOrEqualTo(width), name);
                    }
                    Capture(window, width, "top"); root.Q<ScrollView>().ScrollTo(root.Q<Button>("angels_auto_sort_enable"));
                    for (int frame = 0; frame < 10; frame++) { window.Repaint(); yield return null; }
                    Capture(window, width, "actions");
                }
                root.Q<ObjectField>("angels_auto_sort_folder").value = AssetDatabase.LoadAssetAtPath<DefaultAsset>(_source);
                root.Q<Toggle>("angels_auto_sort_first_party").value = true; root.Q<Toggle>("angels_auto_sort_path_review").value = true;
                var enable = root.Q<Button>("angels_auto_sort_enable"); Assert.That(enable.enabledInHierarchy, Is.True); Assert.That(root.panel, Is.Not.Null);
                using (var submit = NavigationSubmitEvent.GetPooled()) { submit.target = enable; enable.SendEvent(submit); }
                Assert.That(AngelsAutoSort.Inspect().Settings.Enabled, Is.True, "Enable through supported UI controls. " + root.Q<HelpBox>("angels-result").text + " " + Status());
                Assert.That(AngelsAutoSort.Inspect().Settings.SourceFolder, Is.EqualTo(_source));
                var disable = root.Q<Button>("angels_auto_sort_disable");
                using (var submit = NavigationSubmitEvent.GetPooled()) { submit.target = disable; disable.SendEvent(submit); }
                Assert.That(AngelsAutoSort.Inspect().Settings.Enabled, Is.False);
            }
            finally { window.Close(); }
        }

        /// <summary>Creates the naming policy used by the filename test fixtures.</summary>
        private AngelsRenameRules Rules() => new AngelsRenameRules { Category = "Environment", Images = ANGELS_IMAGE_PURPOSE.TEXTURE_OR_SPRITE };
        /// <summary>Enables reviewed automatic naming for the fixture scope.</summary>
        private void EnableNaming(bool recursive = true) => Assert.That(AngelsAutoRename.Enable(_source, recursive, Rules(), true, true), Is.True);
        /// <summary>Builds the expected standardized material name for this fixture.</summary>
        private string NamedTarget(string source) => Path.GetDirectoryName(source).Replace('\\', '/') + "/MAT_Environment_BrickWall" + _suffix + ".mat";
        /// <summary>Creates a material whose unformatted name exercises automatic naming.</summary>
        private string RawMaterial(string directory = null) => Material(directory, "brick wall " + _suffix);

        /// <summary>Default-off naming, cancelled consent, category validation and lookup acknowledgements never rename existing content.</summary>
        [Test] public void NamingDefaultOffAndReviewRequired()
        {
            string path = RawMaterial(); AngelsAutoSort.ProcessPending(); Assert.That(AngelsAutoRename.Inspect().Enabled, Is.False); Assert.That(File.Exists(path), Is.True);
            Assert.Throws<InvalidOperationException>(() => AngelsAutoRename.Enable(_source, true, new AngelsRenameRules(), true, true));
            Assert.Throws<InvalidOperationException>(() => AngelsAutoRename.Enable(_source, true, Rules(), false, true));
            Assert.Throws<InvalidOperationException>(() => AngelsAutoRename.Enable(_source, true, Rules(), true, false));
            AngelsConfirmation.OpenedForTests = window => window.DismissForTests();
            Assert.That(AngelsAutoRename.Enable(_source, true, Rules(), true, true), Is.False); Assert.That(AngelsAutoRename.Inspect().Enabled, Is.False);
        }
        /// <summary>Real import callbacks rename a new material in place with exact GUID/meta retained, without per-import UI.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest] public IEnumerator RenameOnlyDeferredImportRetainsIdentity()
        {
            EnableNaming(); Assert.That(AngelsAutoSort.Inspect().Settings.Enabled, Is.False);
            AngelsConfirmation.OpenedForTests = _ => Assert.Fail("No per-import modal confirmation is allowed.");
            AngelsAssetMoves.CancelProgress = (_, __, ___) => throw new InvalidOperationException("No per-import progress UI.");
            string path = RawMaterial(), guid = AssetDatabase.AssetPathToGUID(path), target = NamedTarget(path); byte[] meta = File.ReadAllBytes(path + ".meta");
            Assert.That(AngelsAutoRename.Inspect().Pending, Is.EqualTo(1)); double limit = EditorApplication.timeSinceStartup + 10;
            while (AssetDatabase.GUIDToAssetPath(guid) == path && EditorApplication.timeSinceStartup < limit) yield return null;
            Assert.That(AssetDatabase.GUIDToAssetPath(guid), Is.EqualTo(target), NamingStatus()); Assert.That(File.ReadAllBytes(target + ".meta"), Is.EqualTo(meta));
            AssetDatabase.ImportAsset(target, ImportAssetOptions.ForceUpdate); AngelsAutoSort.ProcessPending(); Assert.That(AngelsAutoRename.Inspect().Pending, Is.Zero);
        }
        /// <summary>Existing imports are baselined and compliant new names retain their authored category rather than adopting the configured one.</summary>
        [Test] public void ExistingAndCompliantNamesRemainUnchanged()
        {
            string old = RawMaterial(); EnableNaming(); AssetDatabase.ImportAsset(old, ImportAssetOptions.ForceUpdate);
            string canonical = Material(name: "MAT_UserInterface_BrickWall" + _suffix); AngelsAutoSort.ProcessPending();
            Assert.That(File.Exists(old) && File.Exists(canonical), Is.True); Assert.That(AngelsAutoRename.Inspect().Pending, Is.Zero);
        }
        /// <summary>Sorting and naming produce a single exact destination while serialized prefab dependencies retain the material identity.</summary>
        [Test] public void CombinedSortAndRenamePreservesPrefabReference()
        {
            Enable(); EnableNaming(); string material = RawMaterial(), guid = AssetDatabase.AssetPathToGUID(material);
            var instance = GameObject.CreatePrimitive(PrimitiveType.Cube); instance.name = "ENV_Environment_BrickWall" + _suffix;
            instance.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(material);
            string prefab = _source + "/" + instance.name + ".prefab"; PrefabUtility.SaveAsPrefabAsset(instance, prefab); Object.DestroyImmediate(instance); Track(prefab);
            string prefabGuid = AssetDatabase.AssetPathToGUID(prefab); byte[] meta = File.ReadAllBytes(material + ".meta");
            AssetDatabase.SaveAssets(); EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), _scene); AngelsAutoSort.ProcessPending();
            string target = "Assets/_Project/Materials/" + Path.GetFileName(NamedTarget(material));
            Assert.That(AssetDatabase.GUIDToAssetPath(guid), Is.EqualTo(target), NamingStatus()); Assert.That(File.ReadAllBytes(target + ".meta"), Is.EqualTo(meta));
            string prefabTarget = AssetDatabase.GUIDToAssetPath(prefabGuid); var saved = AssetDatabase.LoadAssetAtPath<GameObject>(prefabTarget);
            Assert.That(Path.GetFileName(prefabTarget), Is.EqualTo(Path.GetFileName(prefab))); Assert.That(saved.name, Is.EqualTo(Path.GetFileNameWithoutExtension(prefab)));
            Assert.That(AssetDatabase.GetAssetPath(saved.GetComponent<Renderer>().sharedMaterial), Is.EqualTo(target));
            Assert.That(AngelsAutoRename.Inspect().RecentResults.Any(result => result.Contains("Naming skipped") && result.Contains("Prefabs")), Is.True, NamingStatus());
        }
        /// <summary>Distinct original spellings normalizing to one destination all remain unchanged, without choosing a winner or suffix.</summary>
        [Test] public void NormalizationCollisionsNeverChooseAWinner()
        {
            EnableNaming(); string one = RawMaterial(), two = Material(name: "brick_wall_" + _suffix); AngelsAutoSort.ProcessPending();
            Assert.That(File.Exists(one) && File.Exists(two), Is.True, NamingStatus()); Assert.That(AngelsAutoRename.Inspect().RecentResults.Count(result => result.Contains("collide")), Is.EqualTo(2));
        }
        /// <summary>Occupied canonical names, including their metadata, are preserved byte-for-byte.</summary>
        [Test] public void NamingCollisionPreservesExistingDestination()
        {
            string canonical = Material(name: "MAT_Environment_BrickWall" + _suffix); byte[] bytes = File.ReadAllBytes(canonical), meta = File.ReadAllBytes(canonical + ".meta");
            EnableNaming(); string raw = RawMaterial(); AngelsAutoSort.ProcessPending();
            Assert.That(File.Exists(raw), Is.True); Assert.That(File.ReadAllBytes(canonical), Is.EqualTo(bytes)); Assert.That(File.ReadAllBytes(canonical + ".meta"), Is.EqualTo(meta));
            Assert.That(AngelsAutoRename.Inspect().RecentResults.Any(result => result.Contains("occupied")), Is.True, NamingStatus());
        }
        /// <summary>Disabling one option leaves the other configured and active, drops queued work and never catches up existing imports.</summary>
        /// <param name="disableNaming">Caller-supplied bool input selecting the disable naming for this operation.</param>
        [TestCase(true)] [TestCase(false)] public void IndependentOptionsShareScopeWithoutReprocessing(bool disableNaming)
        {
            Enable(); EnableNaming(); string old = RawMaterial();
            if (disableNaming) AngelsAutoRename.Disable(); else AngelsAutoSort.Disable();
            Assert.That(AngelsAutoRename.Inspect().Pending, Is.Zero); Assert.That(File.Exists(old), Is.True);
            string next = Material(name: "roof tiles " + _suffix), guid = AssetDatabase.AssetPathToGUID(next); AngelsAutoSort.ProcessPending();
            string expected = disableNaming ? "Assets/_Project/Materials/" + Path.GetFileName(next) : _source + "/MAT_Environment_RoofTiles" + _suffix + ".mat";
            Assert.That(AssetDatabase.GUIDToAssetPath(guid), Is.EqualTo(expected), NamingStatus());
            Assert.That(disableNaming ? AngelsAutoSort.Inspect().Active : AngelsAutoRename.Inspect().Active, Is.True);
        }
        /// <summary>Saved naming rules, existing identities and the pending queue resume without applying a startup catch-up scan.</summary>
        [Test] public void NamingRulesAndPendingQueueSurviveReload()
        {
            string old = Material(name: "old stone " + _suffix); EnableNaming(); string fresh = RawMaterial(), guid = AssetDatabase.AssetPathToGUID(fresh);
            using (AngelsAutoSort.Attach(BrickHost.Current.Settings))
            {
                Assert.That(AngelsAutoRename.Inspect().Rules.Category, Is.EqualTo("Environment")); AngelsAutoSort.ProcessPending();
                Assert.That(AssetDatabase.GUIDToAssetPath(guid), Is.EqualTo(NamedTarget(fresh)), NamingStatus()); Assert.That(File.Exists(old), Is.True);
            }
        }
        /// <summary>Loss of naming history pauses rather than renaming old assets when they reimport.</summary>
        /// <param name="malformed">Caller-supplied bool input selecting the malformed for this operation.</param>
        [TestCase(false)] [TestCase(true)] public void MissingNamingHistoryPauses(bool malformed)
        {
            string old = RawMaterial(); EnableNaming(); if (malformed) File.WriteAllText(_cachePath, "{}"); else File.Delete(_cachePath);
            using (AngelsAutoSort.Attach(BrickHost.Current.Settings))
            {
                AssetDatabase.ImportAsset(old, ImportAssetOptions.ForceUpdate); AngelsAutoSort.ProcessPending(); Assert.That(AngelsAutoRename.Inspect().Paused, Is.True); Assert.That(File.Exists(old), Is.True);
            }
        }
        /// <summary>Changing naming guidance or persisted rules invalidates consent before the pending source can be renamed.</summary>
        /// <param name="settings">Caller-supplied bool input selecting the settings for this operation.</param>
        [TestCase(false)] [TestCase(true)] public void NamingGuidanceOrSettingsDriftPauses(bool settings)
        {
            EnableNaming(); string path = RawMaterial(); string target = settings ? _settingsPath : Path.Combine(Path.GetDirectoryName(Application.dataPath), "GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsNamingTechnique.md");
            byte[] original = File.ReadAllBytes(target);
            try
            {
                if (settings) { var changed = BrickHost.Current.Settings.Load<AngelsAutoSortSettings>(AngelsOperations.PackageId); changed.RenameRules.Category = "UserInterface"; BrickHost.Current.Settings.Save(AngelsOperations.PackageId, changed); }
                else File.AppendAllText(target, "\r\n");
                AngelsAutoSort.ProcessPending(); Assert.That(AngelsAutoRename.Inspect().Paused, Is.True); Assert.That(File.Exists(path), Is.True);
            }
            finally { File.WriteAllBytes(target, original); }
        }
        /// <summary>Protected descendants retain their original names even when their parent is explicitly first party.</summary>
        /// <param name="folder">Caller-supplied string input selecting the folder for this operation.</param>
        [TestCase("_ThirdParty")] [TestCase("_Generated")] [TestCase("Resources")]
        public void ProtectedContentIsNeverRenamed(string folder)
        {
            CreateFolder(_source + "/" + folder); EnableNaming(); string raw = RawMaterial(_source + "/" + folder); AngelsAutoSort.ProcessPending(); Assert.That(File.Exists(raw), Is.True);
        }
        /// <summary>Ambiguous or placeholder identities are excluded rather than inventing an identity or treating a legacy prefix as a description.</summary>
        /// <param name="name">Caller-supplied string input selecting the name for this operation.</param>
        [TestCase("New")] [TestCase("FinalV2")] [TestCase("stone (1)")] [TestCase("123stone")] [TestCase("STONE_Environment_Brick")] [TestCase("mat_environment_brickWall")]
        public void AmbiguousDescriptionsAreSkipped(string name)
        {
            EnableNaming(); string path = Material(name: name); AngelsAutoSort.ProcessPending(); Assert.That(File.Exists(path), Is.True, NamingStatus());
        }
        /// <summary>Explicit image purpose and sprite import settings select the reviewed semantic prefix while preserving importer metadata.</summary>
        /// <param name="sprite">Caller-supplied bool input selecting the sprite for this operation.</param>
        [TestCase(false)] [TestCase(true)] public void ImagesRequirePurposeAndUseSpriteSettings(bool sprite)
        {
            string path = _source + "/wall icon " + _suffix + ".png"; var pixels = new Texture2D(2, 2); File.WriteAllBytes(path, pixels.EncodeToPNG()); Object.DestroyImmediate(pixels); AssetDatabase.ImportAsset(path); Track(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path); importer.textureType = sprite ? TextureImporterType.Sprite : TextureImporterType.Default; importer.SaveAndReimport();
            Assert.Throws<InvalidOperationException>(() => AngelsAutoRename.PreviewName(path, new AngelsRenameRules { Category = "Environment" }));
            Assert.That(AngelsAutoRename.PreviewName(path, Rules()), Is.EqualTo((sprite ? "SPR" : "TEX") + "_Environment_WallIcon" + _suffix));
            var artwork = Rules(); artwork.Images = ANGELS_IMAGE_PURPOSE.ARTWORK_OR_REFERENCE; Assert.That(AngelsAutoRename.PreviewName(path, artwork), Does.StartWith("IMG_"));
            EnableNaming(); string copy = _source + "/surface icon " + _suffix + ".png"; File.Copy(path, copy); AssetDatabase.ImportAsset(copy); Track(copy);
            var copyImporter = (TextureImporter)AssetImporter.GetAtPath(copy); copyImporter.textureType = sprite ? TextureImporterType.Sprite : TextureImporterType.Default; copyImporter.SaveAndReimport();
            string guid = AssetDatabase.AssetPathToGUID(copy); byte[] meta = File.ReadAllBytes(copy + ".meta"); AngelsAutoSort.ProcessPending();
            string target = _source + "/" + (sprite ? "SPR" : "TEX") + "_Environment_SurfaceIcon" + _suffix + ".png";
            Assert.That(AssetDatabase.GUIDToAssetPath(guid), Is.EqualTo(target), NamingStatus()); Assert.That(File.ReadAllBytes(target + ".meta"), Is.EqualTo(meta));
        }
        /// <summary>Supported operations and detached rule snapshots cannot bypass review or mutate saved rules through their returned objects.</summary>
        [Test] public void SupportedNamingOperationAndSnapshotsUseOwnerRules()
        {
            var input = new AngelsAutoRenameRequest { Enabled = true, SourceFolder = _source, Rules = Rules(), FirstPartyConfirmed = true, NameAndPathReferencesReviewed = true };
            var request = new ForgeOperationRequest(AngelsOperations.PackageId, "configure_auto_rename", payload: input);
            Assert.That(ForgeOperations.Execute(request).Status, Is.EqualTo(FORGE_OPERATION_STATUS.SUCCEEDED));
            input.Rules.Category = "UserInterface"; var snapshot = AngelsAutoRename.Inspect(); snapshot.Rules.Category = "Gameplay";
            Assert.That(AngelsAutoRename.Inspect().Rules.Category, Is.EqualTo("Environment"));
            input.Enabled = false; Assert.That(ForgeOperations.Execute(request).Status, Is.EqualTo(FORGE_OPERATION_STATUS.SUCCEEDED)); Assert.That(AngelsAutoRename.Inspect().Enabled, Is.False);
        }
        /// <summary>No-code naming controls persist category/consent and expose reachable normal/narrow controls using the same owner service.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest] public IEnumerator NoCodeNamingControlsUseSharedPolicy()
        {
            var window = ScriptableObject.CreateInstance<AngelsWindow>();
            try
            {
                window.Show(); yield return null; typeof(AngelsWindow).GetField("_tool", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(window, 1); window.CreateGUI();
                var root = window.rootVisualElement; root.Q<EnumField>("angels_rename_source").value = ANGELS_NAMING_SOURCE.FILENAME; root.Q<ObjectField>("angels_auto_sort_folder").value = AssetDatabase.LoadAssetAtPath<DefaultAsset>(_source);
                root.Q<TextField>("angels_auto_rename_category").value = "Environment";
                root.Q<Toggle>("angels_auto_sort_first_party").value = true; root.Q<Toggle>("angels_auto_sort_path_review").value = true;
                var enable = root.Q<Button>("angels_auto_rename_enable");
                using (var submit = NavigationSubmitEvent.GetPooled()) { submit.target = enable; enable.SendEvent(submit); }
                Assert.That(AngelsAutoRename.Inspect().Enabled, Is.True, root.Q<HelpBox>("angels-result").text + NamingStatus());
                Assert.That(AngelsAutoRename.Inspect().Rules.Category, Is.EqualTo("Environment"));
                foreach (int width in new[] { 900, 540 })
                {
                    window.position = new Rect(40, 40, width, 760);
                    for (int frame = 0; frame < 25; frame++) { window.Repaint(); yield return null; }
                    var scroll = root.Q<ScrollView>(); scroll.verticalScroller.value = scroll.verticalScroller.highValue;
                    for (int frame = 0; frame < 10; frame++) { window.Repaint(); yield return null; }
                    foreach (string name in new[] { "angels_auto_rename_category", "angels_auto_rename_images", "angels_auto_rename_audio", "angels_auto_rename_enable", "angels_auto_rename_disable" })
                    { var control = root.Q(name); Assert.That(control.worldBound.width, Is.GreaterThan(0), name); Assert.That(control.worldBound.xMin, Is.GreaterThanOrEqualTo(0), name); Assert.That(control.worldBound.xMax, Is.LessThanOrEqualTo(width), name); }
                    Assert.That(root.Q<Button>("angels_auto_rename_disable").worldBound.yMax, Is.LessThanOrEqualTo(760), "Naming opt-out must be reachable by scrolling.");
                    Capture(window, width, "naming");
                }
                var disable = root.Q<Button>("angels_auto_rename_disable"); using (var submit = NavigationSubmitEvent.GetPooled()) { submit.target = disable; disable.SendEvent(submit); }
                Assert.That(AngelsAutoRename.Inspect().Enabled, Is.False);
            }
            finally { window.Close(); }
        }
        /// <summary>Includes naming status and recent outcomes in assertion diagnostics.</summary>
        private static string NamingStatus() { var state = AngelsAutoRename.Inspect(); return state.Detail + "\n" + string.Join("\n", state.RecentResults); }

        /// <summary>Persisted option drift is rejected across reload, and disabling another option cannot approve unreviewed naming rules.</summary>
        /// <param name="disable">Caller-supplied bool input selecting the disable for this operation.</param>
        [TestCase(false)] [TestCase(true)] public void OptionDriftCannotBeApprovedByReloadOrDisable(bool disable)
        {
            EnableNaming(); var saved = BrickHost.Current.Settings.Load<AngelsAutoSortSettings>(AngelsOperations.PackageId);
            if (disable) { saved.Enabled = true; saved.RenameRules.Category = "Gameplay"; }
            else saved.Enabled = true;
            BrickHost.Current.Settings.Save(AngelsOperations.PackageId, saved);
            if (disable) AngelsAutoSort.Disable();
            using (AngelsAutoSort.Attach(BrickHost.Current.Settings))
            { string raw = RawMaterial(); AngelsAutoSort.ProcessPending(); Assert.That(AngelsAutoRename.Inspect().Paused, Is.True); Assert.That(File.Exists(raw), Is.True); }
        }
        /// <summary>Older sort history requires fresh review for the new combined policy rather than guessing unrecorded option consent.</summary>
        [Test] public void OlderSortCachePausesForFreshConsent()
        {
            Enable(); File.WriteAllText(_cachePath, File.ReadAllText(_cachePath).Replace("\"PolicyVersion\":\"4\"", "\"PolicyVersion\":\"1\""));
            using (AngelsAutoSort.Attach(BrickHost.Current.Settings))
            { string raw = RawMaterial(); AngelsAutoSort.ProcessPending(); Assert.That(AngelsAutoSort.Inspect().Paused, Is.True); Assert.That(File.Exists(raw), Is.True); }
        }
        /// <summary>Both opt-outs remain effective when compatible naming guidance is unavailable.</summary>
        [Test] public void BothOptionsCanBeDisabledWithoutGuidance()
        {
            Enable(); EnableNaming(); string target = Path.Combine(Path.GetDirectoryName(Application.dataPath), "GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsNamingTechnique.md"); byte[] bytes = File.ReadAllBytes(target);
            try
            {
                File.Delete(target); AngelsAutoSort.Disable(); AngelsAutoRename.Disable();
                Assert.That(AngelsAutoSort.Inspect().Settings.Enabled, Is.False); Assert.That(AngelsAutoRename.Inspect().Enabled, Is.False);
            }
            finally { File.WriteAllBytes(target, bytes); }
        }
        /// <summary>Audio kind requires an explicit semantic choice and each choice maps to its registered Commandments prefix.</summary>
        /// <param name="purpose">Caller-supplied ANGELS_AUDIO_PURPOSE input selecting the purpose for this operation.</param>
        /// <param name="prefix">Caller-supplied string input selecting the prefix for this operation.</param>
        [TestCase(ANGELS_AUDIO_PURPOSE.SOUND_EFFECT, "SND")]
        [TestCase(ANGELS_AUDIO_PURPOSE.MUSIC, "MUS")]
        [TestCase(ANGELS_AUDIO_PURPOSE.VOICE, "VO")]
        [TestCase(ANGELS_AUDIO_PURPOSE.AMBIENCE, "AMB")]
        public void AudioPurposeControlsRegisteredPrefix(ANGELS_AUDIO_PURPOSE purpose, string prefix)
        {
            string path = _source + "/forest dusk " + _suffix + ".wav";
            using (var stream = File.Create(path)) using (var writer = new BinaryWriter(stream))
            {
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); writer.Write(36 + 1600); writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
                writer.Write(16); writer.Write((short)1); writer.Write((short)1); writer.Write(8000); writer.Write(16000); writer.Write((short)2); writer.Write((short)16);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("data")); writer.Write(1600); writer.Write(new byte[1600]);
            }
            AssetDatabase.ImportAsset(path); Track(path); Assert.That(AssetDatabase.GetMainAssetTypeAtPath(path), Is.EqualTo(typeof(AudioClip)));
            Assert.Throws<InvalidOperationException>(() => AngelsAutoRename.PreviewName(path, Rules()));
            var rules = Rules(); rules.Audio = purpose;
            Assert.That(AngelsAutoRename.PreviewName(path, rules), Is.EqualTo(prefix + "_Environment_ForestDusk" + _suffix));
            Assert.That(AngelsAutoRename.Enable(_source, true, rules, true, true), Is.True);
            string fresh = _source + "/forest dawn " + _suffix + ".wav"; File.Copy(path, fresh); AssetDatabase.ImportAsset(fresh); Track(fresh); string guid = AssetDatabase.AssetPathToGUID(fresh);
            AngelsAutoSort.ProcessPending(); Assert.That(AssetDatabase.GUIDToAssetPath(guid), Is.EqualTo(_source + "/" + prefix + "_Environment_ForestDawn" + _suffix + ".wav"), NamingStatus());
        }
        /// <summary>Standalone animation/controller types use their registered prefixes rather than an invented generic animation type.</summary>
        /// <param name="kind">Caller-supplied string input selecting the kind for this operation.</param>
        /// <param name="prefix">Caller-supplied string input selecting the prefix for this operation.</param>
        /// <param name="extension">Caller-supplied string input selecting the extension for this operation.</param>
        [TestCase("clip", "ANIM", ".anim")]
        [TestCase("controller", "ACTRL", ".controller")]
        [TestCase("override", "AOVR", ".overrideController")]
        public void AnimationKindsUseRegisteredPrefixes(string kind, string prefix, string extension)
        {
            EnableNaming(); string path = _source + "/door motion " + _suffix + extension;
            if (kind == "controller") UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath(path);
            else AssetDatabase.CreateAsset(kind == "clip" ? (Object)new AnimationClip() : new AnimatorOverrideController(), path);
            AssetDatabase.SaveAssets(); Track(path); string guid = AssetDatabase.AssetPathToGUID(path); AngelsAutoSort.ProcessPending();
            Assert.That(AssetDatabase.GUIDToAssetPath(guid), Is.EqualTo(_source + "/" + prefix + "_Environment_DoorMotion" + _suffix + extension), NamingStatus());
        }
        /// <summary>Direct-only consent excludes deeper imports while incoming direct user moves are renamed.</summary>
        [Test] public void NamingScopeAndUserMovesArePreserved()
        {
            CreateFolder(_source + "/Nested"); string moved = Material("Assets/_Project/Materials", "user choice " + _suffix); EnableNaming(false);
            string nested = RawMaterial(_source + "/Nested"), target = _source + "/" + Path.GetFileName(moved); Assert.That(AssetDatabase.MoveAsset(moved, target), Is.Empty);
            AngelsAutoSort.ProcessPending(); Assert.That(File.Exists(nested), Is.True); Assert.That(File.Exists(target), Is.False); Assert.That(NamingStatus(), Does.Contain("UserChoice"));
        }

        /// <summary>Includes sorting status and recent outcomes in assertion diagnostics.</summary>
        private static string Status() { var state = AngelsAutoSort.Inspect(); return state.Detail + "\n" + string.Join("\n", state.RecentResults); }
        /// <summary>Delegates the legacy screenshot capture for the existing window fixture.</summary>
        private static void Capture(EditorWindow window, int width, string position)
        {
            string output = Environment.GetEnvironmentVariable("GGF_ANGELS_RENDER"); if (string.IsNullOrEmpty(output)) return;
            Directory.CreateDirectory(output); const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
            var parent = typeof(EditorWindow).GetField("m_Parent", flags).GetValue(window);
            var render = new RenderTexture((int)window.position.width, (int)window.position.height, 0); var previous = RenderTexture.active; Texture2D pixels = null;
            try
            {
                render.Create(); parent.GetType().GetMethod("GrabPixels", flags).Invoke(parent, new object[] { render, new Rect(0, 0, render.width, render.height) });
                RenderTexture.active = render; pixels = new Texture2D(render.width, render.height, TextureFormat.RGB24, false);
                pixels.ReadPixels(new Rect(0, 0, render.width, render.height), 0, 0); pixels.Apply();
                if (SystemInfo.graphicsUVStartsAtTop)
                {
                    var source = pixels.GetPixels(); var flipped = new Color[source.Length];
                    for (int y = 0; y < render.height; y++) Array.Copy(source, y * render.width, flipped, (render.height - 1 - y) * render.width, render.width);
                    pixels.SetPixels(flipped); pixels.Apply();
                }
                File.WriteAllBytes(Path.Combine(output, "angels_" + width + "_" + position + ".png"), pixels.EncodeToPNG());
            }
            finally { RenderTexture.active = previous; if (pixels) Object.DestroyImmediate(pixels); Object.DestroyImmediate(render); }
        }
    }
}

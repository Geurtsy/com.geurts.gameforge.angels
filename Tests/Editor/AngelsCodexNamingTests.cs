// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Geurts.GameForge.Angels.Editor;
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Geurts.GameForge.Angels.Tests
{
    public sealed partial class AngelsAutoSortTests
    {
        /// <summary>Verifies the persisted uppercase fingerprint format for two known SHA-256 inputs.</summary>
        /// <param name="input">UTF-8 text supplied as naming evidence.</param>
        /// <param name="expected">The corresponding complete uppercase hexadecimal digest.</param>
        [TestCase("", "E3B0C44298FC1C149AFBF4C8996FB92427AE41E4649B934CA495991B7852B855")]
        [TestCase("abc", "BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD")]
        public void NamingFingerprintsRetainTheirPersistedFormat(string input, string expected)
        {
            Assert.That(AngelsCodexNaming.TextHash(input), Is.EqualTo(expected));
            Assert.That(AngelsCodexNaming.BytesHash(System.Text.Encoding.UTF8.GetBytes(input)), Is.EqualTo(expected));
        }

        /// <summary>Prepares a synthetic naming policy with an isolated local project context.</summary>
        /// <returns>Reviewed fixture rules for a simulated Codex request.</returns>
        private AngelsRenameRules CodexRules()
        {
            EnsureNamingContext();
            return new AngelsRenameRules { Category = "UserInterface", Images = ANGELS_IMAGE_PURPOSE.TEXTURE_OR_SPRITE,
                Source = ANGELS_NAMING_SOURCE.CODEX, CodexExecutable = EditorApplication.applicationPath,
                CodexContext = "First-party user interface icons. Describe only the visible shape and color." };
        }
        /// <summary>Enables the fixture's Codex mode through its approved test confirmation.</summary>
        private void EnableCodex() => Assert.That(AngelsAutoRename.Enable(_source, true, CodexRules(), true, true), Is.True);
        /// <summary>Creates and imports a synthetic icon for nonvisual naming assertions.</summary>
        /// <param name="directory">Fixture source directory, or null to use the default.</param>
        /// <param name="label">Fixture filename stem, or null to use the test suffix.</param>
        /// <returns>Unity-relative source path of the imported fixture.</returns>
        private string Icon(string directory = null, string label = null)
        {
            string path = (directory ?? _source) + "/" + (label ?? "capture " + _suffix) + ".png";
            var pixels = new Texture2D(128, 128, TextureFormat.RGBA32, false);
            try
            {
                var colors = new Color[128 * 128];
                for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++)
                    colors[y * 128 + x] = y >= 20 && y <= 108 && Math.Abs(x - 64) <= (108 - y) / 2 ? Color.green : new Color(0.05f, 0.05f, 0.05f, 1);
                pixels.SetPixels(colors); pixels.Apply(); File.WriteAllBytes(path, pixels.EncodeToPNG());
            }
            finally { Object.DestroyImmediate(pixels); }
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path); importer.textureType = TextureImporterType.Default; importer.SaveAndReimport();
            Track(path); return path;
        }
        /// <summary>Creates a schema-valid synthetic rename response without contacting Codex.</summary>
        /// <param name="description">Proposed description to return.</param>
        /// <param name="type">Registered type proposed by the fixture.</param>
        /// <param name="category">Proposed category to return.</param>
        /// <returns>The detached successful response.</returns>
        private static AngelsCodexReply GoodReply(string description = "GreenTriangle", string type = "TEX", string category = "UserInterface") => new AngelsCodexReply
        { Json = "{\"Decision\":\"rename\",\"Type\":\"" + type + "\",\"Category\":\"" + category + "\",\"Description\":\"" + description + "\",\"Reason\":\"The preview shows a green triangle icon.\"}" };
        /// <summary>Pumps the deferred import queue until it finishes or pauses before the deadline.</summary>
        /// <param name="seconds">Maximum seconds to wait for the fixture to settle.</param>
        /// <returns>Enumerator that advances the fixture across Editor updates.</returns>
        private IEnumerator FinishCodex(int seconds = 10)
        {
            double limit = EditorApplication.timeSinceStartup + seconds;
            while (AngelsAutoRename.Inspect().Pending > 0 && !AngelsAutoRename.Inspect().Paused && EditorApplication.timeSinceStartup < limit)
            { AngelsAutoSort.ProcessPending(); yield return null; }
            Assert.That(AngelsAutoRename.Inspect().Pending == 0 || AngelsAutoRename.Inspect().Paused, Is.True, NamingStatus());
        }

        /// <summary>Codex is opt-in and reviews document sharing, account usage and automatic application; additional notes are optional and bounded.</summary>
        [Test] public void CodexEnablementRequiresContextAndReviewsSharing()
        {
            Assert.That(AngelsAutoRename.Inspect().Rules.Source, Is.EqualTo(ANGELS_NAMING_SOURCE.FILENAME));
            var rules = CodexRules(); rules.CodexContext = new string('x', 2001);
            Assert.Throws<InvalidOperationException>(() => AngelsAutoRename.Enable(_source, true, rules, true, true));
            rules.CodexContext = "First-party icon previews";
            string review = null;
            AngelsConfirmation.OpenedForTests = window => { review = window.rootVisualElement.Q<HelpBox>()?.text; window.DismissForTests(); };
            Assert.That(AngelsAutoRename.Enable(_source, true, rules, true, true), Is.False);
            Assert.That(AngelsAutoRename.Inspect().Enabled, Is.False);
            Assert.That(review, Does.Contain("account usage").And.Contain("Automatically apply").And.Contain("First-party icon previews").And.Contain("512 pixels").And.Contain("complete primary GDD").And.Contain("GameDesignManifest.md"));
            Assert.That(review, Does.Contain("RENAMING: Codex").And.Not.Contain("Renaming is off"));
        }

        /// <summary>A real import supplies bounded pixels/context and renames only after validated asynchronous completion, preserving exact GUID/meta bytes.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest] public IEnumerator CodexUsesVisualEvidenceAndPreservesIdentity()
        {
            AngelsCodexInput captured = null;
            AngelsCodexNaming.TransportForTests = (input, token) => { captured = input; return Task.FromResult(GoodReply()); };
            EnableCodex(); string path = Icon(), guid = AssetDatabase.AssetPathToGUID(path); byte[] meta = File.ReadAllBytes(path + ".meta");
            yield return FinishCodex();
            string target = _source + "/TEX_UserInterface_GreenTriangle.png";
            Assert.That(AssetDatabase.GUIDToAssetPath(guid), Is.EqualTo(target), NamingStatus()); Assert.That(File.ReadAllBytes(target + ".meta"), Is.EqualTo(meta));
            Assert.That(captured.Preview.Length, Is.InRange(1, 2 * 1024 * 1024)); Assert.That(captured.Prompt, Does.Contain("OriginalFilename").And.Contain("First-party user interface icons"));
            Assert.That(captured.Prompt, Does.Not.Contain(_source));
            var image = new Texture2D(2, 2); try { image.LoadImage(captured.Preview); Assert.That(image.width <= 512 && image.height <= 512, Is.True); } finally { Object.DestroyImmediate(image); }
        }

        /// <summary>Equal semantic suggestions receive distinct documented names before a combined move, with retained GUIDs.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest] public IEnumerator CodexCollisionsAllocateVersionNumbers()
        {
            AngelsCodexNaming.TransportForTests = (input, token) => Task.FromResult(GoodReply());
            CreateFolder(_source + "/A"); CreateFolder(_source + "/B"); Enable(); EnableCodex();
            string one = Icon(_source + "/A"), two = Icon(_source + "/B");
            string firstGuid = AssetDatabase.AssetPathToGUID(one), secondGuid = AssetDatabase.AssetPathToGUID(two);
            byte[] firstMeta = File.ReadAllBytes(one + ".meta"), secondMeta = File.ReadAllBytes(two + ".meta"); yield return FinishCodex();
            Assert.That(File.Exists(one) || File.Exists(two), Is.False, NamingStatus());
            string first = AssetDatabase.GUIDToAssetPath(firstGuid), second = AssetDatabase.GUIDToAssetPath(secondGuid);
            Assert.That(new[] { Path.GetFileName(first), Path.GetFileName(second) }, Is.EquivalentTo(new[] { "TEX_UserInterface_GreenTriangle.png", "TEX_UserInterface_GreenTriangle_0.png" }), NamingStatus());
            Assert.That(File.ReadAllBytes(first + ".meta"), Is.EqualTo(firstMeta)); Assert.That(File.ReadAllBytes(second + ".meta"), Is.EqualTo(secondMeta));
        }

        /// <summary>Uncertain visual identity retains the original name, and no filename-derived fallback is invented.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest] public IEnumerator UncertainCodexReplyEstimatesName()
        {
            AngelsCodexNaming.TransportForTests = (input, token) => Task.FromResult(new AngelsCodexReply { Json = "{\"Decision\":\"skip\",\"Type\":\"\",\"Category\":\"\",\"Description\":\"\",\"Reason\":\"The specific asset identity is unclear.\"}" });
            EnableCodex(); string path = Icon(), guid = AssetDatabase.AssetPathToGUID(path); yield return FinishCodex();
            Assert.That(AssetDatabase.GUIDToAssetPath(guid), Is.Not.EqualTo(path)); Assert.That(AngelsAutoRename.Inspect().Paused, Is.False); Assert.That(NamingStatus(), Does.Contain("identity is unclear"));
        }

        /// <summary>Malformed, extra, duplicate, malicious or placeholder responses never become asset paths.</summary>
        /// <param name="json">Caller-supplied string input selecting the json for this operation.</param>
        [TestCase("{\"Decision\":\"rename\",\"Type\":\"TEX\",\"Category\":\"UserInterface\",\"Description\":\"../Escape\",\"Reason\":\"Evidence\"}")]
        [TestCase("{\"Decision\":\"rename\",\"Type\":\"TEX\",\"Category\":\"UserInterface\",\"Description\":\"FinalV2\",\"Reason\":\"Evidence\"}")]
        [TestCase("{\"Decision\":\"rename\",\"Type\":\"TEX\",\"Category\":\"UserInterface\",\"Description\":\"GreenTriangle\",\"Reason\":\"Evidence\",\"Path\":\"outside\"}")]
        [TestCase("{\"Decision\":\"rename\",\"Type\":\"TEX\",\"Category\":\"UserInterface\",\"Description\":\"GreenTriangle\",\"Description\":\"Escape\"}")]
        [TestCase("{\"Decision\":\"skip\",\"Type\":\"\",\"Category\":\"\",\"Description\":\"StillRename\",\"Reason\":\"Uncertain\"}")]
        [TestCase("{\"Decision\":\"rename\",\"Type\":\"TEX\",\"Category\":\"UserInterface\",\"Description\":\"Asset123\",\"Reason\":\"Evidence\"}")]
        [TestCase("{\"Decision\":\"rename\",\"Type\":\"TEX\",\"Category\":\"UserInterface\",\"Description\":\"GreenTriangle\",\"Reason\":\"\"}")]
        [TestCase("not json")]
        public void InvalidCodexRepliesAreRejected(string json)
        {
            string path = Icon(); var rules = CodexRules(); var input = AngelsCodexNaming.Prepare(path, rules);
            Assert.Throws<IOException>(() => AngelsCodexNaming.Complete(input, new AngelsCodexReply { Json = json }, rules)); Assert.That(File.Exists(path), Is.True);
        }

        /// <summary>A failure pauses without repeating paid requests or mutating the source.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest] public IEnumerator FailedCodexRequestPausesWithoutRetry()
        {
            int calls = 0;
            AngelsCodexNaming.TransportForTests = (input, token) => { Interlocked.Increment(ref calls); return Task.FromResult(new AngelsCodexReply { Failure = "Codex timed out; test the connection." }); };
            EnableCodex(); string path = Icon(); yield return FinishCodex();
            Assert.That(AngelsAutoRename.Inspect().Paused, Is.True); Assert.That(File.Exists(path), Is.True);
            for (int i = 0; i < 5; i++) AngelsAutoSort.ProcessPending(); Assert.That(calls, Is.EqualTo(1));
        }

        /// <summary>Changing the importer while inference runs invalidates its source snapshot and leaves the original name.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest] public IEnumerator ChangedAssetDiscardsCodexReply()
        {
            var reply = new TaskCompletionSource<AngelsCodexReply>();
            AngelsCodexNaming.TransportForTests = (input, token) => reply.Task;
            EnableCodex(); string path = Icon(); AngelsAutoSort.ProcessPending();
            var importer = AssetImporter.GetAtPath(path); importer.userData = "Changed after Codex input"; importer.SaveAndReimport();
            reply.SetResult(GoodReply()); yield return FinishCodex();
            Assert.That(AngelsAutoRename.Inspect().Paused, Is.True); Assert.That(File.Exists(path), Is.True); Assert.That(NamingStatus(), Does.Contain("changed"));
        }

        /// <summary>A material suggestion includes its source texture snapshot, so changing that texture invalidates the detached visual evidence.</summary>
        [Test] public void ChangedMaterialTextureDiscardsCodexReply()
        {
            string texture = Icon(), path = _source + "/surface sample.mat";
            var material = new Material(Shader.Find("Unlit/Texture")); material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texture);
            AssetDatabase.CreateAsset(material, path); AssetDatabase.SaveAssets(); Track(path);
            var rules = CodexRules(); var input = AngelsCodexNaming.Prepare(path, rules);
            Assert.That(input.Evidence.VisualSource, Is.EqualTo(texture));
            File.AppendAllText(texture + ".meta", "\n");
            Assert.Throws<InvalidOperationException>(() => AngelsCodexNaming.Complete(input, GoodReply(), rules));
            Assert.That(File.Exists(path), Is.True);
        }

        /// <summary>An explicit user move cancels pending inference and never applies a late naming reply to the moved asset.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest] public IEnumerator MovingAssetCancelsItsCodexRequest()
        {
            var reply = new TaskCompletionSource<AngelsCodexReply>(); CancellationToken captured = default; int calls = 0;
            AngelsCodexNaming.TransportForTests = (input, token) => { captured = token; Interlocked.Increment(ref calls); return reply.Task; };
            EnableCodex(); string path = Icon(); AngelsAutoSort.ProcessPending();
            double limit = EditorApplication.timeSinceStartup + 5; while (calls == 0 && EditorApplication.timeSinceStartup < limit) yield return null;
            string moved = _source + "/AuthoredLocation.png"; Assert.That(AssetDatabase.MoveAsset(path, moved), Is.Empty);
            Assert.That(captured.IsCancellationRequested, Is.True); reply.SetResult(GoodReply());
            for (int frame = 0; frame < 5; frame++) { AngelsAutoSort.ProcessPending(); yield return null; }
            Assert.That(File.Exists(moved), Is.True); Assert.That(AngelsAutoRename.Inspect().Pending, Is.Zero);
        }

        /// <summary>Changing saved naming context while inference runs cannot approve the old result.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest] public IEnumerator ChangedContextPausesActiveCodexWork()
        {
            var reply = new TaskCompletionSource<AngelsCodexReply>(); AngelsCodexNaming.TransportForTests = (input, token) => reply.Task;
            EnableCodex(); string path = Icon(); AngelsAutoSort.ProcessPending();
            var saved = BrickHost.Current.Settings.Load<AngelsAutoSortSettings>(AngelsOperations.PackageId); saved.RenameRules.CodexContext = "Different reviewed domain";
            BrickHost.Current.Settings.Save(AngelsOperations.PackageId, saved); reply.SetResult(GoodReply()); yield return FinishCodex();
            Assert.That(AngelsAutoRename.Inspect().Paused, Is.True); Assert.That(File.Exists(path), Is.True);
        }

        /// <summary>Completed source evidence resumes after reload without another paid naming request.</summary>
        [Test] public void CompletedCodexEvidenceSurvivesReloadWithoutResend()
        {
            EnableCodex(); string path = Icon(); var rules = CodexRules(); var input = AngelsCodexNaming.Prepare(path, rules);
            var evidence = AngelsCodexNaming.Complete(input, GoodReply(), rules);
            var cacheType = typeof(AngelsAutoSort).GetNestedType("Cache", BindingFlags.NonPublic);
            object cache = JsonUtility.FromJson(File.ReadAllText(_cachePath), cacheType);
            cacheType.GetField("CodexNames").SetValue(cache, new[] { evidence }); File.WriteAllText(_cachePath, JsonUtility.ToJson(cache));
            int calls = 0; AngelsCodexNaming.TransportForTests = (request, token) => { calls++; return Task.FromResult(GoodReply()); };
            using (AngelsAutoSort.Attach(BrickHost.Current.Settings))
            {
                AngelsAutoSort.ProcessPending(); Assert.That(calls, Is.Zero); Assert.That(AngelsAutoRename.Inspect().Paused, Is.False, NamingStatus());
                Assert.That(File.Exists(_source + "/TEX_UserInterface_GreenTriangle.png"), Is.True, NamingStatus());
            }
        }

        /// <summary>Connection inspection starts no inference; execution shares the reviewed public async connection path without enabling naming.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest] public IEnumerator ConnectionOperationChecksWithoutEnablingNaming()
        {
            int calls = 0; AngelsCodexNaming.TransportForTests = (input, token) => { Interlocked.Increment(ref calls); return Task.FromResult(new AngelsCodexReply { Json = "{\"Decision\":\"skip\",\"Type\":\"\",\"Category\":\"\",\"Description\":\"\",\"Reason\":\"Angels connection ready.\"}" }); };
            var request = new ForgeOperationRequest(AngelsOperations.PackageId, "test_codex_connection", arguments: new Dictionary<string, string> { { "executable", EditorApplication.applicationPath } });
            Assert.That(ForgeOperations.Inspect(request).Status, Is.EqualTo(FORGE_OPERATION_STATUS.SUCCEEDED)); Assert.That(calls, Is.Zero);
            var pending = ForgeOperations.ExecuteAsync(request); while (!pending.IsCompleted) yield return null;
            Assert.That(pending.Result.Status, Is.EqualTo(FORGE_OPERATION_STATUS.SUCCEEDED), pending.Result.Detail);
            Assert.That(calls, Is.EqualTo(1)); Assert.That(AngelsAutoRename.Inspect().Enabled, Is.False);
        }

        /// <summary>Opting out cancels active inference and discards late replies.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest] public IEnumerator DisableDuringCodexRequestDiscardsLateReply()
        {
            var reply = new TaskCompletionSource<AngelsCodexReply>();
            AngelsCodexNaming.TransportForTests = (input, token) => reply.Task;
            EnableCodex(); string path = Icon(); AngelsAutoSort.ProcessPending(); AngelsAutoRename.Disable(); reply.SetResult(GoodReply());
            for (int frame = 0; frame < 5; frame++) { AngelsAutoSort.ProcessPending(); yield return null; }
            Assert.That(File.Exists(path), Is.True); Assert.That(AngelsAutoRename.Inspect().Enabled, Is.False); Assert.That(AngelsAutoRename.Inspect().Pending, Is.Zero);
        }

        /// <summary>Reload never resends an interrupted request through the account.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest] public IEnumerator ReloadDuringCodexRequestPausesWithoutResend()
        {
            int calls = 0; var reply = new TaskCompletionSource<AngelsCodexReply>();
            AngelsCodexNaming.TransportForTests = (input, token) => { Interlocked.Increment(ref calls); return reply.Task; };
            EnableCodex(); string path = Icon(); AngelsAutoSort.ProcessPending();
            double limit = EditorApplication.timeSinceStartup + 5; while (calls == 0 && EditorApplication.timeSinceStartup < limit) yield return null;
            using (AngelsAutoSort.Attach(BrickHost.Current.Settings))
            {
                Assert.That(AngelsAutoRename.Inspect().Paused, Is.True); reply.SetResult(GoodReply());
                AngelsAutoSort.ProcessPending(); Assert.That(calls, Is.EqualTo(1)); Assert.That(File.Exists(path), Is.True);
            }
        }

        /// <summary>Baseline assets remain preserved while incoming structured names and animation receive Codex classification.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest] public IEnumerator CodexQueriesIncomingStructuredNamesAndAnimation()
        {
            int calls = 0; AngelsCodexNaming.TransportForTests = (input, token) => { Interlocked.Increment(ref calls); return Task.FromResult(input.Evidence.Source.EndsWith(".anim") ? GoodReply("PanelOpen", "ANIM", "MainMenu") : GoodReply()); };
            string old = Icon(); EnableCodex(); AssetDatabase.ImportAsset(old, ImportAssetOptions.ForceUpdate);
            string compliant = Icon(label: "TEX_UserInterface_Authored" + _suffix);
            string clip = _source + "/open motion.anim"; AssetDatabase.CreateAsset(new AnimationClip(), clip); Track(clip); AssetDatabase.SaveAssets();
            yield return FinishCodex(); Assert.That(calls, Is.EqualTo(2)); Assert.That(File.Exists(old), Is.True); Assert.That(File.Exists(compliant) || File.Exists(clip), Is.False, NamingStatus());
        }

        /// <summary>Codex has no project writes, account override environment, external connectors, hooks, shell, browsing or persistent session flags.</summary>
        [Test] public void CodexArgumentsRetainReadOnlyBoundaries()
        {
            var args = AngelsCodexNaming.Arguments("C:/gf/fixture", true);
            Assert.That(args, Does.Contain("read-only").And.Contain("--ephemeral").And.Contain("--ignore-user-config").And.Contain("--ignore-rules").And.Contain("--image"));
            Assert.That(args, Does.Not.Contain("danger-full-access"));
            Assert.That(args, Does.Not.Contain("--disable"), "Older desktop CLIs reject unknown optional feature names before sending a request.");
            foreach (string flag in new[] { "shell_tool", "apps", "hooks", "plugins", "multi_agent", "memories", "browser_use", "computer_use", "skill_search", "image_generation", "view_image" }) Assert.That(args, Does.Contain("features." + flag + "=false"));
            Assert.That(args, Does.Contain("web_search=\"disabled\"").And.Contain("project_doc_max_bytes=0"));
            Assert.That(args.Skip(args.Length - 2), Is.EqualTo(new[] { "--", "-" }), "Image paths must not consume the stdin prompt marker.");
        }

        /// <summary>CLI failures provide a remedy without exposing raw account or input text.</summary>
        /// <param name="diagnostic">Representative private subprocess output.</param>
        /// <param name="remedy">The required user action.</param>
        [TestCase("Error: Unknown feature flag: view_image PRIVATE_DATA", "Update Codex")]
        [TestCase("Error: authentication failed PRIVATE_DATA", "Sign in again")]
        [TestCase("unclassified failure PRIVATE_DATA", "Test the connection")]
        public void CodexFailureProvidesSafeRemedy(string diagnostic, string remedy)
        {
            Assert.That(AngelsCodexNaming.ProcessFailure(1, diagnostic), Does.Contain(remedy).And.Contain("code 1").And.Contain("No automatic retry").And.Not.Contain("PRIVATE_DATA"));
        }

        /// <summary>Editor controls save the same Codex rules, expose a sharing warning, and keep opt-out reachable at normal and narrow widths.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest] public IEnumerator NoCodeCodexControlsShareSupportedPolicy()
        {
            EnsureNamingContext();
            var window = ScriptableObject.CreateInstance<AngelsWindow>();
            try
            {
                window.Show(); yield return null; typeof(AngelsWindow).GetField("_tool", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(window, 1); window.CreateGUI();
                var root = window.rootVisualElement; root.Q<ObjectField>("angels_auto_sort_folder").value = AssetDatabase.LoadAssetAtPath<DefaultAsset>(_source);
                var draft = typeof(AngelsWindow).GetField("_codexDraft", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(window);
                draft.GetType().GetField("Executable").SetValue(draft, EditorApplication.applicationPath);
                draft.GetType().GetField("Notes").SetValue(draft, "First-party user interface icons");
                draft.GetType().GetMethod("Edited", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(draft, null);
                yield return null; yield return null;
                Assert.That(root.Q<IMGUIContainer>("angels_codex_authoring"), Is.Not.Null);
                var tree = typeof(AngelsWindow).GetField("_codexTree", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(window);
                var recheck = root.Q<Button>("angels-recheck"); using (var submit = NavigationSubmitEvent.GetPooled()) { submit.target = recheck; recheck.SendEvent(submit); }
                Assert.That(typeof(AngelsWindow).GetField("_codexTree", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(window), Is.SameAs(tree));
                Assert.That(root.Q<HelpBox>("angels_codex_project_context").text, Does.Contain("primary game design").And.Contain(_contextDocument));
                AngelsCodexNaming.TransportForTests = (_, __) => Task.FromResult(new AngelsCodexReply { Json = "{\"Decision\":\"skip\",\"Type\":\"\",\"Category\":\"\",\"Description\":\"\",\"Reason\":\"Angels connection ready.\"}" });
                var check = root.Q<Button>("angels_codex_check"); using (var submit = NavigationSubmitEvent.GetPooled()) { submit.target = check; check.SendEvent(submit); }
                for (int frame = 0; frame < 10; frame++) yield return null;
                Assert.That(typeof(AngelsWindow).GetField("_codexConnected", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(window), Is.True);
                root.Q<Toggle>("angels_auto_sort_first_party").value = true; root.Q<Toggle>("angels_auto_sort_path_review").value = true;
                var enable = root.Q<Button>("angels_auto_rename_enable"); using (var submit = NavigationSubmitEvent.GetPooled()) { submit.target = enable; enable.SendEvent(submit); }
                var sort = root.Q<Button>("angels_auto_sort_enable"); using (var submit = NavigationSubmitEvent.GetPooled()) { submit.target = sort; sort.SendEvent(submit); }
                Assert.That(AngelsAutoRename.Inspect().Rules.Source, Is.EqualTo(ANGELS_NAMING_SOURCE.CODEX), root.Q<HelpBox>("angels-result").text);
                Assert.That(AngelsAutoSort.Inspect().Settings.Enabled, Is.True);
                Assert.That(root.Q<HelpBox>("angels_auto_rename_status").text, Does.Contain("images and audio included").And.Not.Contain("SKIP"));
                foreach (int width in new[] { 900, 540 })
                {
                    window.position = new Rect(40, 40, width, 760);
                    for (int frame = 0; frame < 20; frame++) { window.Repaint(); yield return null; }
                    var scroll = root.Q<ScrollView>(); scroll.ScrollTo(root.Q<IMGUIContainer>("angels_codex_authoring"));
                    for (int frame = 0; frame < 10; frame++) { window.Repaint(); yield return null; }
                    Capture(window, width, "codex_connection");
                    scroll.ScrollTo(root.Q<HelpBox>("angels_codex_project_context"));
                    for (int frame = 0; frame < 10; frame++) { window.Repaint(); yield return null; }
                    Capture(window, width, "codex_context");
                    scroll.verticalScroller.value = scroll.verticalScroller.highValue;
                    for (int frame = 0; frame < 10; frame++) { window.Repaint(); yield return null; }
                    scroll.ScrollTo(root.Q<ProgressBar>("angels_rename_progress"));
                    for (int frame = 0; frame < 10; frame++) { window.Repaint(); yield return null; }
                    Assert.That(root.Q<ProgressBar>("angels_rename_progress").resolvedStyle.height, Is.GreaterThanOrEqualTo(40)); Capture(window, width, "rename_progress");
                    scroll.ScrollTo(root.Q<IMGUIContainer>("angels_ignore_authoring"));
                    for (int frame = 0; frame < 10; frame++) { window.Repaint(); yield return null; } Capture(window, width, "ignore_boxes");
                    scroll.ScrollTo(root.Q<ProgressBar>("angels_reorganise_progress"));
                    for (int frame = 0; frame < 10; frame++) { window.Repaint(); yield return null; }
                    Assert.That(root.Q<ProgressBar>("angels_reorganise_progress").resolvedStyle.height, Is.GreaterThanOrEqualTo(40)); Capture(window, width, "reorganise_progress");
                }
            }
            finally { window.Close(); }
        }

        /// <summary>Opt-in signed-in inference matches a synthetic preview with primary game vocabulary, with no identity seeded in the asset filename or additional notes.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest] public IEnumerator RealCodexUsesPrimaryGameVocabulary()
        {
            string executable = Environment.GetEnvironmentVariable("GGF_CODEX_REAL");
            if (string.IsNullOrEmpty(executable)) Assert.Ignore("Real account request is opt-in; set GGF_CODEX_REAL to a signed-in CLI executable for release evidence.");
            var rules = CodexRules(); rules.CodexExecutable = executable;
            File.WriteAllText(_contextDocument, "# Game design\r\n**Version:** 1.0.0\r\nThe bright green triangular faction emblem represents the VerdantBeacon faction. Other shapes and colors do not represent this faction.\r\n");
            rules.CodexContext = "";
            Assert.That(AngelsAutoRename.Enable(_source, true, rules, true, true), Is.True); string path = Icon(), guid = AssetDatabase.AssetPathToGUID(path);
            yield return FinishCodex(140);
            Assert.That(AngelsAutoRename.Inspect().Paused, Is.False, NamingStatus());
            string target = AssetDatabase.GUIDToAssetPath(guid); Assert.That(target, Does.Contain("VerdantBeacon"), NamingStatus());
            string jobs = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Library/GeurtsGameForge/AngelsCodex");
            Assert.That(Directory.Exists(jobs) ? Directory.GetDirectories(jobs).Length : 0, Is.Zero, "Real inference must remove its temporary preview and response.");
        }

        /// <summary>Actual Windows child-process cancellation/timeout drains large output, stops only the owned child and removes request files without account usage.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest] public IEnumerator CodexProcessCancellationStopsOwnedChild() => CheckOwnedProcess(false);

        /// <summary>The production 120-second timeout ends a nonresponsive executable without a naming result, account request or automatic retry.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest] public IEnumerator CodexProcessTimeoutStopsOwnedChild() => CheckOwnedProcess(true);

        /// <summary>Verifies the owned child process is stopped after the selected timeout or cancellation.</summary>
        /// <param name="timeout">Whether to exercise the normal timeout rather than explicit cancellation.</param>
        /// <returns>Enumerator that observes the disposable process and its outcome.</returns>
        private IEnumerator CheckOwnedProcess(bool timeout)
        {
            string executable = Environment.GetEnvironmentVariable("GGF_CODEX_PROCESS_EXE"), readiness = Environment.GetEnvironmentVariable("GGF_CODEX_PROCESS_READY");
            if (string.IsNullOrEmpty(executable) || string.IsNullOrEmpty(readiness)) Assert.Ignore("Opt-in process fixture requires GGF_CODEX_PROCESS_EXE and GGF_CODEX_PROCESS_READY; compile Tools~/Validation/CodexProcessFixture.cs outside the project.");
            if (File.Exists(readiness)) File.Delete(readiness);
            using (var cancel = new CancellationTokenSource())
            {
                var pending = AngelsCodexNaming.RequestAsync(new AngelsCodexInput { Root = AngelsOperations.ProjectRoot, Executable = executable, Prompt = "Disposable lifecycle test; use no account." }, cancel.Token);
                try
                {
                    double started = EditorApplication.timeSinceStartup;
                    while (!File.Exists(readiness) && !pending.IsCompleted && EditorApplication.timeSinceStartup - started < 15) yield return null;
                    Assert.That(File.Exists(readiness), Is.True, "Controlled executable did not signal readiness.");
                    int id = int.Parse(File.ReadAllText(readiness));
                    using (var child = System.Diagnostics.Process.GetProcessById(id))
                    {
                        Assert.That(Path.GetFullPath(child.MainModule.FileName), Is.EqualTo(Path.GetFullPath(executable)).IgnoreCase);
                        if (!timeout) cancel.Cancel();
                        double deadline = started + (timeout ? 140 : 25);
                        while (!pending.IsCompleted && EditorApplication.timeSinceStartup < deadline) yield return null;
                        Assert.That(pending.IsCompleted, Is.True, "Owned process did not finish within its bound.");
                        var reply = pending.GetAwaiter().GetResult();
                        Assert.That(reply.Json, Is.Null); Assert.That(reply.Cancelled, Is.EqualTo(!timeout));
                        if (timeout) Assert.That(reply.Failure, Does.Contain("120 seconds")); else Assert.That(reply.Failure, Is.Null);
                        Assert.That(child.HasExited, Is.True, "Cancellation/timeout must stop the exact fixture child.");
                    }
                    string jobs = Path.Combine(AngelsOperations.ProjectRoot, "Library/GeurtsGameForge/AngelsCodex");
                    Assert.That(Directory.Exists(jobs) ? Directory.GetDirectories(jobs).Length : 0, Is.Zero, "Request files must be removed after owned process termination.");
                }
                finally { cancel.Cancel(); if (File.Exists(readiness)) File.Delete(readiness); if (File.Exists(readiness + ".tmp")) File.Delete(readiness + ".tmp"); }
            }
        }
    }
}

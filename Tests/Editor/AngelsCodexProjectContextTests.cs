// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Geurts.GameForge.Angels.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.TestTools;

namespace Geurts.GameForge.Angels.Tests
{
    public sealed partial class AngelsAutoSortTests
    {
        private string _contextManifest, _contextDocument;
        private byte[] _contextOriginalManifest;
        private readonly List<string> _contextFolders = new List<string>();

        /// <summary>Creates a disposable registered primary design document and retains the prior manifest.</summary>
        private void EnsureNamingContext()
        {
            if (_contextDocument != null) return;
            foreach (string path in new[] { "Docs", "Docs/GameDesign" })
                if (!Directory.Exists(path)) { Directory.CreateDirectory(path); _contextFolders.Add(path); }
            _contextManifest = BuildForgeGameDesign.ManifestPath;
            _contextOriginalManifest = File.Exists(_contextManifest) ? File.ReadAllBytes(_contextManifest) : null;
            _contextDocument = "Docs/GameDesign/AngelsNamingContext_" + _suffix + ".md";
            File.WriteAllText(_contextDocument, "# Naming context fixture\r\n**Version:** 1.0.0\r\nFirst-party user interface uses geometric icons. Name observed content without inventing game features.\r\n");
            BuildForgeGameDesign.Import(AngelsOperations.ProjectRoot, Path.GetFullPath(_contextDocument));
        }
        /// <summary>Restores the original fixture manifest and removes only the owned temporary context.</summary>
        private void CleanupNamingContext()
        {
            if (_contextManifest != null) Restore(_contextManifest, _contextOriginalManifest);
            if (_contextDocument != null && File.Exists(_contextDocument)) File.Delete(_contextDocument);
            foreach (string path in _contextFolders.AsEnumerable().Reverse())
                if (Directory.Exists(path) && !Directory.EnumerateFileSystemEntries(path).Any()) Directory.Delete(path, false);
            _contextFolders.Clear(); _contextManifest = null; _contextDocument = null; _contextOriginalManifest = null;
        }

        /// <summary>Capture follows the current entry/manifest owners and primary document, without reading unrelated files or requiring additional notes.</summary>
        [Test] public void ProjectContextReadsPrimaryAndCommandmentsWithoutScanning()
        {
            var rules = CodexRules(); rules.CodexContext = "";
            string unrelated = "Docs/GameDesign/Unrelated_" + _suffix + ".md";
            try
            {
                File.WriteAllText(unrelated, "UNRELATED_CONTENT_MUST_NOT_BE_SENT");
                string path = Icon(); var input = AngelsCodexNaming.Prepare(path, rules);
                Assert.That(input.Prompt, Does.Contain("TYPE_Category_Description").And.Contain("GeurtsNamingTechnique.md").And.Contain("First-party user interface uses geometric icons"));
                Assert.That(input.Prompt, Does.Not.Contain("UNRELATED_CONTENT_MUST_NOT_BE_SENT").And.Not.Contain("## Required validation before publication"));
                Assert.That(input.Evidence.ProjectContextHash, Has.Length.EqualTo(64));
                var status = AngelsCodexNaming.InspectProjectContext();
                Assert.That(status.Ready, Is.True, status.Detail); Assert.That(status.PrimaryDocument, Is.EqualTo(_contextDocument));
                Assert.That(status.DocumentCount, Is.EqualTo(Geurts.GameForge.God.Editor.CommandmentsPackageRegistry.Read(AngelsOperations.ProjectRoot).EntryRelativePath == "AGENTS.md" ? 13 : Geurts.GameForge.God.Editor.CommandmentsPackageRegistry.Read(AngelsOperations.ProjectRoot).UsesJsonRegistry ? 14 : 13)); Assert.That(status.Utf8Bytes, Is.InRange(1, AngelsCodexProjectContext.MaximumContextBytes));
            }
            finally { if (File.Exists(unrelated)) File.Delete(unrelated); }
        }

        /// <summary>Registry-only byte changes invalidate cached naming consent without reading another document.</summary>
        [Test] public void RegistryByteDriftInvalidatesNamingContextIdentity()
        {
            var rules = CodexRules();
            string registry = Path.Combine(AngelsOperations.ProjectRoot, "GeurtsGameForgeCommandments", Geurts.GameForge.God.Editor.CommandmentsPackageRegistry.RegistryPath);
            Assert.That(File.Exists(registry), Is.True, "This regression requires the new registry candidate.");
            byte[] before = File.ReadAllBytes(registry);
            try
            {
                string path = Icon(); var first = AngelsCodexNaming.Prepare(path, rules);
                File.AppendAllText(registry, "\r\n ");
                var second = AngelsCodexNaming.Prepare(path, rules);
                Assert.That(second.Evidence.ProjectContextHash, Is.Not.EqualTo(first.Evidence.ProjectContextHash));
                Assert.That(second.Prompt, Does.Contain("selected_document_records_only_metadata_is_not_rule_reading"));
            }
            finally { File.WriteAllBytes(registry, before); }
        }

        /// <summary>Missing routing is actionable and blocks enablement without a paid request or guessed primary.</summary>
        [Test] public void MissingPrimaryBlocksProjectAwareEnablement()
        {
            var rules = CodexRules(); byte[] manifest = File.ReadAllBytes(_contextManifest);
            try
            {
                File.Delete(_contextManifest);
                Assert.That(AngelsCodexNaming.InspectProjectContext().Ready, Is.False);
                var error = Assert.Throws<InvalidOperationException>(() => AngelsAutoRename.Enable(_source, true, rules, true, true));
                Assert.That(error.Message, Does.Contain("GameDesignManifest.md").And.Contain("primary"));
                Assert.That(AngelsAutoRename.Inspect().Enabled, Is.False);
            }
            finally { File.WriteAllBytes(_contextManifest, manifest); }
        }

        /// <summary>The reviewed document bytes cannot change while the enablement confirmation is open.</summary>
        [Test] public void ChangedPrimaryDuringEnablementRejectsConsent()
        {
            var rules = CodexRules();
            AngelsConfirmation.OpenedForTests = window => { File.AppendAllText(_contextDocument, "Changed design fact.\r\n"); Accept(window); };
            var error = Assert.Throws<InvalidOperationException>(() => AngelsAutoRename.Enable(_source, true, rules, true, true));
            Assert.That(error.Message, Does.Contain("game-design context changed"));
            Assert.That(AngelsAutoRename.Inspect().Enabled, Is.False);
        }

        /// <summary>Changed game facts invalidate an in-flight result before an asset or its GUID can move.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest] public IEnumerator ChangedPrimaryDiscardsInFlightSuggestion()
        {
            var reply = new TaskCompletionSource<AngelsCodexReply>(); AngelsCodexNaming.TransportForTests = (input, token) => reply.Task;
            EnableCodex(); string path = Icon(), guid = AssetDatabase.AssetPathToGUID(path); AngelsAutoSort.ProcessPending();
            File.AppendAllText(_contextDocument, "The faction vocabulary changed.\r\n"); reply.SetResult(GoodReply());
            yield return FinishCodex();
            Assert.That(AngelsAutoRename.Inspect().Paused, Is.True, NamingStatus());
            Assert.That(AssetDatabase.GUIDToAssetPath(guid), Is.EqualTo(path));
            Assert.That(NamingStatus(), Does.Contain("context changed"));
        }

        /// <summary>Manifest drift after enablement pauses before sending any next request.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest] public IEnumerator ChangedDesignManifestPausesBeforeRequest()
        {
            int calls = 0; AngelsCodexNaming.TransportForTests = (input, token) => { calls++; return Task.FromResult(GoodReply()); };
            EnableCodex(); File.AppendAllText(_contextManifest, "\r\nChanged project routing notes.\r\n");
            string path = Icon(); yield return FinishCodex();
            Assert.That(calls, Is.Zero); Assert.That(File.Exists(path), Is.True); Assert.That(AngelsAutoRename.Inspect().Paused, Is.True);
        }

        /// <summary>A Commandments subject outside the old naming fingerprint still invalidates detached context evidence.</summary>
        [Test] public void ChangedTechnicalContextDiscardsPreparedSuggestion()
        {
            var rules = CodexRules(); var input = AngelsCodexNaming.Prepare(Icon(), rules);
            string guidance = "GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md"; byte[] previous = File.ReadAllBytes(guidance);
            try
            {
                File.AppendAllText(guidance, "\r\nChanged technical context.\r\n");
                Assert.Throws<InvalidOperationException>(() => AngelsCodexNaming.Complete(input, GoodReply(), rules));
            }
            finally { File.WriteAllBytes(guidance, previous); }
        }

        /// <summary>The existing UTF-16 GDD import contract remains supported without rewriting design bytes.</summary>
        [Test] public void BomMarkedUtf16PrimaryIsReadWithoutRewriting()
        {
            CodexRules(); var encoding = new UnicodeEncoding(true, true, true);
            byte[] original = encoding.GetPreamble().Concat(encoding.GetBytes("# Design\r\n**Version:** 1.0.0\r\nThe emblem belongs to the VerdantBeacon faction.\r\n")).ToArray();
            File.WriteAllBytes(_contextDocument, original);
            var snapshot = AngelsCodexProjectContext.Capture();
            Assert.That(snapshot.GameDesign[1].Text, Does.Contain("VerdantBeacon"));
            Assert.That(File.ReadAllBytes(_contextDocument), Is.EqualTo(original));
        }

        /// <summary>Oversized primary context is rejected before enablement and is never silently truncated.</summary>
        [Test] public void OversizedPrimaryBlocksEnablement()
        {
            var rules = CodexRules(); File.WriteAllText(_contextDocument, new string('x', AngelsCodexProjectContext.MaximumDocumentBytes + 1));
            Assert.That(AngelsCodexNaming.InspectProjectContext().Ready, Is.False);
            Assert.Throws<InvalidOperationException>(() => AngelsAutoRename.Enable(_source, true, rules, true, true));
            Assert.That(AngelsAutoRename.Inspect().Enabled, Is.False);
        }

        /// <summary>Audience filtering excludes maintainer/human context and keeps marker examples inside fences literal.</summary>
        [Test] public void ContextAudienceFilteringKeepsGameUseAndLiteralExamples()
        {
            string text = "<!-- GEURTS-AUDIENCE: AI-READ -->\nShared\n<!-- GEURTS-SECTION:BEGIN HUMAN-ONLY -->\nHumanSecret\n<!-- GEURTS-SECTION:END -->\n<!-- GEURTS-SECTION:BEGIN FORGE-DEVELOPMENT-ONLY -->\nMaintainerOnly\n<!-- GEURTS-SECTION:END -->\n```markdown\n<!-- GEURTS-SECTION:BEGIN HUMAN-ONLY -->\nLiteralExample\n<!-- GEURTS-SECTION:END -->\n```\nRequiredTail\n";
            string selected = AngelsCodexProjectContext.GameUseText(text);
            Assert.That(selected, Does.Contain("Shared").And.Contain("LiteralExample").And.Contain("RequiredTail"));
            Assert.That(selected, Does.Not.Contain("HumanSecret").And.Not.Contain("MaintainerOnly"));
        }

        /// <summary>Malformed audience boundaries cannot widen the document scope shared with Codex.</summary>
        /// <param name="text">Caller-supplied string input selecting the text for this operation.</param>
        [TestCase("<!-- GEURTS-SECTION:BEGIN HUMAN-ONLY -->\nUnclosed")]
        [TestCase("<!-- GEURTS-SECTION:END -->")]
        [TestCase("<!-- GEURTS-AUDIENCE: UNRECOGNIZED -->")]
        [TestCase("<!-- GEURTS-SECTION:BEGIN HUMAN-ONLY -->\n<!-- GEURTS-SECTION:BEGIN AI-READ -->")]
        [TestCase("```markdown\nUnclosed")]
        public void MalformedContextAudienceFailsClosed(string text) => Assert.Throws<InvalidOperationException>(() => AngelsCodexProjectContext.GameUseText(text));
    }
}

// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Linq;
using System.Text;
using Geurts.GameForge.God.Editor;
using NUnit.Framework;
using UnityEngine;

namespace Geurts.GameForge.Angels.Editor.Tests
{
    /// <summary>Exercises portable root routing, exact migration and byte preservation in a disposable project.</summary>
    internal sealed class PortableCodexGuideTests
    {
        private string _root;
        private string guide => Path.Combine(_root, "AGENTS.md");
        /// <summary>Prepares a disposable fixture so these checks preserve the active project.</summary>
        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "GeurtsPortable_" + Guid.NewGuid().ToString("N"));
            string docs = Path.Combine(_root, CommandmentsIntegration.ManagedContentDirectory); Directory.CreateDirectory(Path.Combine(docs, "GeurtsTechniques"));
            string installed = Path.Combine(Path.GetDirectoryName(Application.dataPath), CommandmentsIntegration.ManagedContentDirectory);
            foreach (string relative in new[] { "AGENTS.md", "AI_READ_FIRST.md", "GeurtsTechniqueManifest.md", CodexGuideInstaller.TechniquePath, Geurts.GameForge.God.Editor.CommandmentsPackageRegistry.RegistryPath }) if (File.Exists(Path.Combine(installed, relative))) File.Copy(Path.Combine(installed, relative), Path.Combine(docs, relative));
        }
        /// <summary>Removes only the temporary project owned by this fixture.</summary>
        [TearDown] public void TearDown() { if (Directory.Exists(_root)) Directory.Delete(_root, true); }
        /// <summary>Checks original BOM and newline bytes through explicit installation and a subsequent identical check.</summary>
        /// <param name="newline">Original line ending used by the user guide.</param>
        [TestCase("\r\n")]
        [TestCase("\n")]
        public void UserBytesAndBomSurviveInstallAndIdempotentRepeat(string newline)
        {
            byte[] existing = new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes("# User rules" + newline + "Keep this instruction." + newline)).ToArray(); File.WriteAllBytes(guide, existing);
            Assert.That(PortableCodexGuide.Install(_root, _ => true), Is.True);
            byte[] installed = File.ReadAllBytes(guide); Assert.That(installed.Take(existing.Length), Is.EqualTo(existing));
            Assert.That(Encoding.UTF8.GetString(installed), Does.Contain("./GeurtsGameForgeCommandments/" + (CommandmentsPackageRegistry.GetEntryPath(_root) == "AGENTS.md" ? "AGENTS.md" : "AI_READ_FIRST.md"))); Assert.That(Encoding.UTF8.GetString(installed), Does.Not.Contain(_root.Replace('\\', '/')));
            Assert.That(PortableCodexGuide.Install(_root, _ => throw new Exception("No review needed for identical bytes.")), Is.True); Assert.That(File.ReadAllBytes(guide), Is.EqualTo(installed));
        }
        /// <summary>Verifies suffix Instructions Outside Managed Block Remain Byte Identical.</summary>
        [Test]
        public void SuffixInstructionsOutsideManagedBlockRemainByteIdentical()
        {
            PortableCodexGuide.Install(_root, _ => true); File.AppendAllText(guide, "\n# User suffix\nDo exactly this.\n", new UTF8Encoding(false));
            byte[] before = File.ReadAllBytes(guide); Assert.That(PortableCodexGuide.Inspect(_root).RoutingState, Is.EqualTo("ready")); Assert.That(File.ReadAllBytes(guide), Is.EqualTo(before));
        }
        /// <summary>Verifies complete Project Relocation Keeps Routing Ready.</summary>
        [Test]
        public void CompleteProjectRelocationKeepsRoutingReady()
        {
            PortableCodexGuide.Install(_root, _ => true); string moved = _root + "_moved"; Directory.Move(_root, moved); _root = moved;
            Assert.That(PortableCodexGuide.Inspect(_root).RoutingState, Is.EqualTo("ready"));
        }
        /// <summary>Verifies cancel And Concurrent Target Edit Cause No Replacement.</summary>
        [Test]
        public void CancelAndConcurrentTargetEditCauseNoReplacement()
        {
            byte[] original = Encoding.UTF8.GetBytes("User instructions."); File.WriteAllBytes(guide, original);
            Assert.That(PortableCodexGuide.Install(_root, _ => false), Is.False); Assert.That(File.ReadAllBytes(guide), Is.EqualTo(original));
            Assert.Throws<IOException>(() => PortableCodexGuide.Install(_root, _ => { File.WriteAllText(guide, "Concurrent user edit"); return true; })); Assert.That(File.ReadAllText(guide), Is.EqualTo("Concurrent user edit"));
        }
        /// <summary>Verifies concurrent Guidance Edit Causes No Guide Replacement.</summary>
        [Test]
        public void ConcurrentGuidanceEditCausesNoGuideReplacement()
        {
            File.WriteAllText(guide, "User instructions.");
            Assert.Throws<IOException>(() => PortableCodexGuide.Install(_root, _ => { File.AppendAllText(Path.Combine(_root, CommandmentsIntegration.ManagedContentDirectory, CommandmentsPackageRegistry.GetEntryPath(_root)), "\r\nChanged"); return true; }));
            Assert.That(File.ReadAllText(guide), Is.EqualTo("User instructions."));
        }
        /// <summary>Verifies malformed Or Conflicting Guide Is Preserved.</summary>
        [TestCase("<!-- GEURTS-CODEX-ROOT:BEGIN version=\"9.0.0\" -->\nChanged\n<!-- GEURTS-CODEX-ROOT:END -->")]
        [TestCase("<!-- GEURTS-CODEX-ROOT:BEGIN version=\"1.0.0\" -->")]
        [TestCase("Read C:/Old/GeurtsGameForgeCommandments/AI_READ_FIRST.md")]
        [TestCase("Read C:/Old/GeurtsGameForgeCommandments/AGENTS.md")]
        public void MalformedOrConflictingGuideIsPreserved(string content)
        {
            File.WriteAllText(guide, content); byte[] before = File.ReadAllBytes(guide);
            Assert.That(PortableCodexGuide.Inspect(_root).RoutingState, Is.EqualTo("conflict")); Assert.Throws<InvalidDataException>(() => PortableCodexGuide.Install(_root, _ => true)); Assert.That(File.ReadAllBytes(guide), Is.EqualTo(before));
        }
        /// <summary>Verifies exact Legacy Generated Guide Migrates Without Absolute Path.</summary>
        [Test]
        public void ExactLegacyGeneratedGuideMigratesWithoutAbsolutePath()
        {
            File.WriteAllBytes(guide, CodexGuideInstaller.Load(_root)); Assert.That(PortableCodexGuide.Install(_root, _ => true), Is.True);
            Assert.That(File.ReadAllText(guide), Does.Contain("GEURTS-CODEX-ROOT:BEGIN")); Assert.That(File.ReadAllText(guide), Does.Not.Contain(_root.Replace('\\', '/')));
        }
        /// <summary>Migrates only the exact frozen legacy selected guide under the current single-entry authority.</summary>
        /// <param name="modified">Whether to add user text to the historical payload.</param>
        [TestCase(false)]
        [TestCase(true)]
        public void HistoricalSelectedGuideMigratesToDirectSingleEntry(bool modified)
        {
            string technique = File.ReadAllText(Path.Combine(_root, CommandmentsIntegration.ManagedContentDirectory, CodexGuideInstaller.TechniquePath)).Replace("\r\n", "\n");
            var legacy = System.Text.RegularExpressions.Regex.Match(technique,
                @"(?m)^<!-- GEURTS-CODEX-LEGACY-GUIDE-BEGIN version=""1\.1\.0"" -->\n```markdown\n(?<body>[\s\S]*?)^```\n<!-- GEURTS-CODEX-LEGACY-GUIDE-END -->$");
            Assert.That(legacy.Success, Is.True);
            string oldEntry = Path.Combine(_root, CommandmentsIntegration.ManagedContentDirectory, CodexGuideInstaller.EntryPath).Replace('\\', '/');
            string text = legacy.Groups["body"].Value.Replace(CodexGuideInstaller.EntryPlaceholder, oldEntry);
            if (modified) text += "\nKeep this personal note.\n";
            byte[] original = new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes(text)).ToArray();
            File.WriteAllBytes(guide, original);

            if (modified)
            {
                Assert.Throws<InvalidDataException>(() => PortableCodexGuide.Install(_root, _ => throw new Exception("A disputed guide must not reach confirmation.")));
                Assert.That(File.ReadAllBytes(guide), Is.EqualTo(original));
            }
            else
            {
                Assert.That(PortableCodexGuide.Inspect(_root).RoutingState, Is.EqualTo("needs_update"));
                Assert.That(File.ReadAllBytes(guide), Is.EqualTo(original), "Inspection must preserve the historical bytes.");
                Assert.That(PortableCodexGuide.Install(_root, _ => true), Is.True);
                Assert.That(File.ReadAllText(guide), Does.Contain("./GeurtsGameForgeCommandments/AGENTS.md").And.Not.Contain("AI_READ_FIRST.md").And.Not.Contain("GeurtsTechniqueManifest.md"));
                Assert.That(File.ReadAllBytes(guide).Take(3), Is.EqualTo(new byte[] { 0xef, 0xbb, 0xbf }));
            }
        }
        /// <summary>Known old managed blocks upgrade while both surrounding user regions retain their exact bytes.</summary>
        [Test]
        public void ExactHistoricalPortableBlockUpgradesAndPreservesSurroundings()
        {
            string technique = File.ReadAllText(Path.Combine(_root, CommandmentsIntegration.ManagedContentDirectory, CodexGuideInstaller.TechniquePath)).Replace("\r\n", "\n");
            var historical = System.Text.RegularExpressions.Regex.Match(technique, @"(?m)^<!-- GEURTS-CODEX-LEGACY-ROOT-TEMPLATE:BEGIN version=""1\.0\.0"" -->\n```markdown\n(?<body>[\s\S]*?)^```\n<!-- GEURTS-CODEX-LEGACY-ROOT-TEMPLATE:END -->$");
            Assert.That(historical.Success, Is.True);
            string prefix = "\uFEFF# User prefix\nRetain me.\n", suffix = "\n# User suffix\nRetain me too.\n";
            File.WriteAllText(guide, prefix + "<!-- GEURTS-CODEX-ROOT:BEGIN version=\"1.0.0\" -->\n" + historical.Groups["body"].Value + "<!-- GEURTS-CODEX-ROOT:END -->" + suffix, new UTF8Encoding(false));
            Assert.That(PortableCodexGuide.Install(_root, _ => true), Is.True);
            string result = File.ReadAllText(guide, new UTF8Encoding(false));
            Assert.That(result, Does.StartWith(prefix.TrimStart('\uFEFF')).And.EndWith(suffix));
            Assert.That(File.ReadAllBytes(guide).Take(3), Is.EqualTo(new byte[] { 0xef, 0xbb, 0xbf }));
            string templateVersion = CommandmentsPackageRegistry.Read(_root).GetVersion(CodexGuideInstaller.TechniquePath) == "1.5.0" ? "1.2.0" : "1.1.0";
            Assert.That(result, Does.Contain("version=\"" + templateVersion + "\"").And.Contain("GeurtsGameForgeCommandments/AGENTS.md").And.Not.Contain("AI_READ_FIRST.md"));
        }
        /// <summary>Verifies missing Documentation And Missing Guide Remain Separate States.</summary>
        [Test]
        public void MissingDocumentationAndMissingGuideRemainSeparateStates()
        {
            var readyDocs = PortableCodexGuide.Inspect(_root); Assert.That(readyDocs.DocumentationReady, Is.True); Assert.That(readyDocs.RoutingState, Is.EqualTo("missing"));
            File.Delete(Path.Combine(_root, CommandmentsIntegration.ManagedContentDirectory, CommandmentsPackageRegistry.GetEntryPath(_root))); var missingDocs = PortableCodexGuide.Inspect(_root); Assert.That(missingDocs.DocumentationReady, Is.False); Assert.That(missingDocs.RoutingState, Is.EqualTo("unavailable")); Assert.That(File.Exists(guide), Is.False);
        }
        /// <summary>Verifies invalid Utf8 And Directory Target Are Preserved.</summary>
        [Test]
        public void InvalidUtf8AndDirectoryTargetArePreserved()
        {
            File.WriteAllBytes(guide, new byte[] { 0xff, 0xfe, 0x00 }); Assert.Throws<DecoderFallbackException>(() => PortableCodexGuide.Install(_root, _ => true)); Assert.That(File.ReadAllBytes(guide), Is.EqualTo(new byte[] { 0xff, 0xfe, 0x00 }));
            File.Delete(guide); Directory.CreateDirectory(guide); Assert.Throws<IOException>(() => PortableCodexGuide.Install(_root, _ => true)); Assert.That(Directory.Exists(guide), Is.True);
        }
    }
}

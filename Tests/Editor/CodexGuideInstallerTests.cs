// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.

using System;
using System.Collections;
using System.IO;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Geurts.GameForge.Angels.Editor.Tests
{
    internal sealed class CodexGuideInstallerTests
    {
        private string _root;
        private string _project;
        private string _destination;
        private string _documentation;

        /// <summary>Use the real documentation-owned template in a temporary project and separate destination.</summary>
        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "GeurtsCodexGuide-" + Guid.NewGuid().ToString("N"));
            _project = Path.Combine(_root, "Unity project with spaces");
            _destination = Path.Combine(_root, "User selected folder", "AGENTS.md");
            _documentation = Path.Combine(_project, Geurts.GameForge.God.Editor.CommandmentsIntegration.ManagedContentDirectory);
            Directory.CreateDirectory(Path.GetDirectoryName(_destination));
            Directory.CreateDirectory(Path.Combine(_documentation, "GeurtsTechniques"));
            string installedDocs = Path.Combine(Path.GetDirectoryName(Application.dataPath),
                Geurts.GameForge.God.Editor.CommandmentsIntegration.ManagedContentDirectory);
            foreach (string relative in new[] { "AGENTS.md", "AI_READ_FIRST.md", "GeurtsTechniqueManifest.md", CodexGuideInstaller.TechniquePath, Geurts.GameForge.God.Editor.CommandmentsPackageRegistry.RegistryPath })
                if (File.Exists(Path.Combine(installedDocs, relative))) File.Copy(Path.Combine(installedDocs, relative), Path.Combine(_documentation, relative));
        }

        /// <summary>Remove only the test-owned temporary tree.</summary>
        [TearDown]
        public void TearDown() => Directory.Delete(_root, true);

        /// <summary>Verifies ownership Only Technique Revision Retains The Exact Guide Payload And Requires Manifest Parity.</summary>
        [TestCase("1.1.0")]
        [TestCase("1.1.1")]
        [TestCase("1.2.0")]
        [TestCase("1.3.0")]
        public void OwnershipOnlyTechniqueRevisionRetainsTheExactGuidePayloadAndRequiresManifestParity(string version)
        {
            string technique = Path.Combine(_documentation, CodexGuideInstaller.TechniquePath);
            string manifest = Path.Combine(_documentation, "GeurtsTechniqueManifest.md");
            byte[] expected = CodexGuideInstaller.LoadLegacy(_project);
            string text = File.ReadAllText(technique).Replace("\r\n", "\n");
            if (text.Contains("GEURTS-CODEX-LEGACY-GUIDE-BEGIN"))
            {
                var historical = System.Text.RegularExpressions.Regex.Match(text, @"(?m)^<!-- GEURTS-CODEX-LEGACY-GUIDE-BEGIN version=""1\.1\.0"" -->\n```markdown\n(?<body>[\s\S]*?)^```\n<!-- GEURTS-CODEX-LEGACY-GUIDE-END -->$");
                text = "**Version:** " + version + "\n<!-- GEURTS-CODEX-GUIDE-BEGIN version=\"1.1.0\" -->\n```markdown\n" + historical.Groups["body"].Value + "```\n<!-- GEURTS-CODEX-GUIDE-END -->";
            }
            else text = System.Text.RegularExpressions.Regex.Replace(text, @"(?m)^\*\*Version:\*\* [0-9.]+", "**Version:** " + version);
            string index = File.ReadAllText(manifest);
            if (index.Contains("GEURTS-REGISTRY"))
            {
                var registry = Geurts.GameForge.God.Editor.CommandmentsPackageRegistry.Read(_project);
                index = "**Version:** " + registry.PackageVersion + "\n<!-- GEURTS-PACKAGE-FILES:BEGIN -->\n| Path | Version | Role |\n|---|---:|---|\n" +
                    string.Join("\n", System.Linq.Enumerable.Select(registry.Paths, path => "| `" + path + "` | " + registry.GetVersion(path) + " | Fixture. |")) + "\n<!-- GEURTS-PACKAGE-FILES:END -->";
            }
            index = System.Text.RegularExpressions.Regex.Replace(index, @"(GeurtsAgentTechnique\.md` \| )[0-9.]+", "${1}" + version);
            index = index.Replace("0.68.0", "0.67.5");
            File.WriteAllText(technique, text);
            File.WriteAllText(manifest, index);
            File.Delete(Path.Combine(_documentation, "AGENTS.md"));
            Assert.That(CodexGuideInstaller.Load(_project), Is.EqualTo(expected));
            File.WriteAllText(manifest, index.Replace("GeurtsAgentTechnique.md` | " + version, "GeurtsAgentTechnique.md` | 1.1.99"));
            Assert.Throws<InvalidDataException>(() => CodexGuideInstaller.Load(_project));
            File.WriteAllText(manifest, index);
            File.Delete(Path.Combine(_documentation, "AI_READ_FIRST.md"));
            Assert.Throws<FileNotFoundException>(() => CodexGuideInstaller.Load(_project));
        }

        /// <summary>Changed authority prose invalidates an already reviewed guide even when its rendered payload is unchanged.</summary>
        [Test]
        public void AuthorityBytesChangedDuringReviewPreserveTheSelectedGuide()
        {
            File.WriteAllText(_destination, "User guide");
            Assert.Throws<IOException>(() => CodexGuideInstaller.Install(_project, _destination, _ =>
            {
                string entry = Geurts.GameForge.God.Editor.CommandmentsPackageRegistry.GetEntryPath(_project);
                File.AppendAllText(Path.Combine(_documentation, entry), "\r\nChanged authority prose");
                return true;
            }));
            Assert.That(File.ReadAllText(_destination), Is.EqualTo("User guide"));
        }

        /// <summary>Verifies guide Changed During Confirmation Is Preserved.</summary>
        [Test] public void GuideChangedDuringConfirmationIsPreserved()
        {
            File.WriteAllText(_destination, "reviewed");
            Assert.Throws<IOException>(() => CodexGuideInstaller.Install(_project, _destination, _ => { File.WriteAllText(_destination, "concurrent"); return true; }));
            Assert.That(File.ReadAllText(_destination), Is.EqualTo("concurrent"));
        }

        /// <summary>The external guide points to the exact Unity project, and an accepted repeat replaces it.</summary>
        [Test]
        public void SelectedExternalFolderReceivesTheExactEntryPointAndSupportsOverwrite()
        {
            Assert.That(BuildForgeIntegration.IsCodexGuideInstalled(_project, _destination), Is.False);
            Assert.That(CodexGuideInstaller.Install(_project, _destination, message =>
            {
                Assert.That(message, Does.Contain(_destination));
                Assert.That(message, Does.Contain(CodexGuideInstaller.GetEntryPoint(_project)));
                Assert.That(message, Does.Contain("overwrite all of its contents"));
                return true;
            }), Is.True);
            string guide = File.ReadAllText(_destination);
            Assert.That(guide, Does.Contain(CodexGuideInstaller.GetEntryPoint(_project)));
            Assert.That(guide, Does.Contain("AGENTS.md"));
            Assert.That(guide, Does.Contain("Every update, however small"));
            Assert.That(guide, Does.Not.Contain("{{"));
            Assert.That(File.Exists(Path.Combine(_project, "AGENTS.md")), Is.False);
            Assert.That(BuildForgeIntegration.IsCodexGuideInstalled(_project, _destination), Is.True);
            Assert.That(File.ReadAllBytes(_destination), Is.EqualTo(BuildForgeIntegration.LoadCodexGuide(_project)));
            File.WriteAllText(_destination, "local changes");
            Assert.That(BuildForgeIntegration.IsCodexGuideInstalled(_project, _destination), Is.False);
            Assert.That(CodexGuideInstaller.Install(_project, _destination, _ => true), Is.True);
            Assert.That(File.ReadAllText(_destination), Is.EqualTo(guide));
        }

        /// <summary>Explicit selection can replace the old project-root route.</summary>
        [Test]
        public void SelectedProjectRootCanReplaceTheDeprecatedGuide()
        {
            string target = Path.Combine(_project, "AGENTS.md");
            File.WriteAllText(target, "Read GeurtsGameForgeCommandments/AGENTS.md");
            Assert.That(CodexGuideInstaller.Install(_project, target, _ => true), Is.True);
            Assert.That(File.ReadAllText(target), Does.Contain(CodexGuideInstaller.GetEntryPoint(_project)));
            Assert.That(File.ReadAllText(target), Does.Not.Contain("Documentation/AGENTS.md"));
        }

        /// <summary>Declining replacement preserves exact existing bytes and timestamps.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void CancelDoesNotCreateOrChangeTheSelectedGuide(bool exists)
        {
            byte[] original = Encoding.Unicode.GetBytes("user-owned guide");
            if (exists) File.WriteAllBytes(_destination, original);
            DateTime timestamp = File.GetLastWriteTimeUtc(_destination);
            Assert.That(CodexGuideInstaller.Install(_project, _destination, _ => false), Is.False);
            Assert.That(File.Exists(_destination), Is.EqualTo(exists));
            if (exists)
            {
                Assert.That(File.ReadAllBytes(_destination), Is.EqualTo(original));
                Assert.That(File.GetLastWriteTimeUtc(_destination), Is.EqualTo(timestamp));
            }
            Assert.That(CodexGuideInstaller.Install(_project, "", _ => throw new Exception("Must not confirm")), Is.False);
        }

        /// <summary>Missing or malformed installed documentation cannot damage an existing guide.</summary>
        [TestCase("entry")]
        [TestCase("technique")]
        [TestCase("manifest")]
        [TestCase("placeholder")]
        [TestCase("duplicate")]
        public void InvalidDocumentationFailsBeforeConfirmationOrMutation(string error)
        {
            File.WriteAllText(_destination, "keep me");
            string technique = Path.Combine(_documentation, CodexGuideInstaller.TechniquePath);
            if (error == "entry") File.Delete(Path.Combine(_documentation, Geurts.GameForge.God.Editor.CommandmentsPackageRegistry.GetEntryPath(_project)));
            else if (error == "technique") File.Delete(technique);
            else if (error == "manifest") File.WriteAllText(Path.Combine(_documentation, Geurts.GameForge.God.Editor.CommandmentsPackageRegistry.GetEntryPath(_project)), "# unrelated");
            else if (error == "placeholder") File.WriteAllText(technique, File.ReadAllText(technique).Replace(CodexGuideInstaller.EntryPlaceholder, "missing"));
            else File.AppendAllText(technique, File.ReadAllText(technique));
            bool confirmed = false;
            Assert.Catch<Exception>(() => CodexGuideInstaller.Install(_project, _destination, _ => confirmed = true));
            Assert.That(confirmed, Is.False);
            Assert.That(File.ReadAllText(_destination), Is.EqualTo("keep me"));
        }

        /// <summary>The guide must remain outside documentation replacement and project-authored design paths.</summary>
        [TestCase("GeurtsGameForgeCommandments")]
        [TestCase("GeurtsGameForgeDocumentation")]
        [TestCase("Docs/GameDesign")]
        public void ProtectedDestinationsAreRejected(string relative)
        {
            string folder = Path.Combine(_project, relative);
            Directory.CreateDirectory(folder);
            string target = Path.Combine(folder, "AGENTS.md");
            byte[] original = File.Exists(target) ? File.ReadAllBytes(target) : null;
            Assert.Throws<InvalidDataException>(() => CodexGuideInstaller.Install(_project, target, _ => true));
            Assert.Throws<InvalidDataException>(() => BuildForgeIntegration.IsCodexGuideInstalled(_project, target));
            Assert.That(File.Exists(target), Is.EqualTo(original != null));
            if (original != null) Assert.That(File.ReadAllBytes(target), Is.EqualTo(original));
        }

        /// <summary>An existing directory cannot be mistaken for a guide file.</summary>
        [Test]
        public void DirectoryAtTheSelectedFileIsPreserved()
        {
            Directory.CreateDirectory(_destination);
            Assert.Throws<IOException>(() => CodexGuideInstaller.Install(_project, _destination, _ => true));
            Assert.Throws<IOException>(() => BuildForgeIntegration.IsCodexGuideInstalled(_project, _destination));
            Assert.That(Directory.Exists(_destination), Is.True);
        }

        /// <summary>A checklist cannot mistake an unrelated filename or invalid source for a completed guide.</summary>
        [Test]
        public void ChecklistRejectsUnselectedOrInvalidGuide()
        {
            Assert.That(BuildForgeIntegration.IsCodexGuideInstalled(_project, null), Is.False);
            Assert.Throws<InvalidDataException>(() => BuildForgeIntegration.IsCodexGuideInstalled(_project,
                Path.Combine(Path.GetDirectoryName(_destination), "AGENT.md")));
            File.WriteAllBytes(_destination, BuildForgeIntegration.LoadCodexGuide(_project));
            File.Delete(Path.Combine(_documentation, Geurts.GameForge.God.Editor.CommandmentsPackageRegistry.GetEntryPath(_project)));
            Assert.Catch<Exception>(() => BuildForgeIntegration.IsCodexGuideInstalled(_project, _destination));
        }

        /// <summary>The real confirmation writes only after an explicit click, never on Enter, Escape or close.</summary>
        [TestCase("cancel")]
        [TestCase("close")]
        [TestCase("Return")]
        [TestCase("KeypadEnter")]
        [TestCase("Escape")]
        [TestCase("install")]
        public void RealConfirmationHonorsCancelAndExplicitInstall(string action)
        {
            File.WriteAllText(_destination, "original guide");
            bool cancelFocused = false;
            try
            {
                CodexGuideConfirmation.OpenedForTests = window =>
                {
                    VisualElement root = window.rootVisualElement;
                    cancelFocused = root.focusController.focusedElement == root.Q<Button>("cancel-install");
                    if (action == "install" || action == "cancel")
                    {
                        Button button = root.Q<Button>(action == "install" ? "confirm-install" : "cancel-install");
                        using (var submit = NavigationSubmitEvent.GetPooled()) { submit.target = button; button.SendEvent(submit); }
                    }
                    else if (action != "close")
                    {
                        using (KeyDownEvent key = KeyDownEvent.GetPooled('\0',
                               (KeyCode)Enum.Parse(typeof(KeyCode), action), EventModifiers.None))
                        {
                            key.target = root;
                            root.SendEvent(key);
                        }
                    }
                    root.schedule.Execute(window.Close);
                };
                Assert.That(CodexGuideInstaller.Install(_project, _destination, CodexGuideConfirmation.Confirm),
                    Is.EqualTo(action == "install"));
                Assert.That(cancelFocused, Is.True);
                if (action == "install")
                    Assert.That(File.ReadAllText(_destination), Does.Contain(CodexGuideInstaller.GetEntryPoint(_project)));
                else
                    Assert.That(File.ReadAllText(_destination), Is.EqualTo("original guide"));
            }
            finally { CodexGuideConfirmation.OpenedForTests = null; }
        }

        /// <summary>Queues only one workflow outside the requesting event and drops work when its owner closes.</summary>
        [UnityTest]
        public IEnumerator WindowActionsAreDeferredCoalescedAndCancelledOnClose()
        {
            var window = ScriptableObject.CreateInstance<AngelsWindow>();
            var actionMethod = typeof(AngelsWindow).GetMethod("Action", BindingFlags.Instance | BindingFlags.NonPublic);
            int invocations = 0;
            try
            {
                window.CreateGUI();
                Func<string> action = () => { invocations++; return "Fixture action completed."; };
                actionMethod.Invoke(window, new object[] { action });
                actionMethod.Invoke(window, new object[] { action });
                Assert.That(invocations, Is.Zero, "Actions must not execute within the requesting UI event.");
                yield return null;
                yield return null;
                Assert.That(invocations, Is.EqualTo(1), "Repeated clicks must not queue duplicate reviews.");
                actionMethod.Invoke(window, new object[] { action });
                UnityEngine.Object.DestroyImmediate(window);
                yield return null;
                Assert.That(invocations, Is.EqualTo(1), "Closing the owner must cancel its queued work.");
            }
            finally { if (window != null) UnityEngine.Object.DestroyImmediate(window); }
        }
    }
}

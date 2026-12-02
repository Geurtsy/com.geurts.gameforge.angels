// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections;
using System.IO;
using System.Linq;
#if UNITY_EDITOR_WIN
using System.Runtime.InteropServices;
#endif
using System.Text;
using Geurts.GameForge.Angels.Editor;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Geurts.GameForge.Angels.Tests
{
    /// <summary>Exercises Build Forge Git Attributes behavior with isolated inputs and owned fixture cleanup.</summary>
    public sealed class BuildForgeGitAttributesTests
    {
        private const string Rules = "Assets/Plugins/FMOD/**/*.bundle text eol=lf\nAssets/Plugins/FMOD/**/Info.plist text eol=lf\n";
        private string _root;
        private string Target => Path.Combine(_root, ".gitattributes");
        private string Template => Path.Combine(_root, BuildForgeGitAttributes.DocumentationPath);

        /// <summary>Copies the installed documentation into a uniquely owned temporary project.</summary>
        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "GeurtsAttributesTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.GetDirectoryName(Template));
            string project = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            File.Copy(Path.Combine(project, BuildForgeGitAttributes.DocumentationPath), Template);
            File.Copy(Path.Combine(project, "GeurtsGameForgeCommandments/GeurtsTechniqueManifest.md"),
                Path.Combine(_root, "GeurtsGameForgeCommandments/GeurtsTechniqueManifest.md"));
            string authority = "GeurtsGameForgeCommandments/AGENTS.md";
            if (File.Exists(Path.Combine(project, authority))) File.Copy(Path.Combine(project, authority), Path.Combine(_root, authority));
            string registry = "GeurtsGameForgeCommandments/" + Geurts.GameForge.God.Editor.CommandmentsPackageRegistry.RegistryPath;
            if (File.Exists(Path.Combine(project, registry))) File.Copy(Path.Combine(project, registry), Path.Combine(_root, registry));
        }

        /// <summary>Removes only this fixture and clears its temporary read-only flag.</summary>
        [TearDown]
        public void TearDown()
        {
            if (File.Exists(Target)) File.SetAttributes(Target, FileAttributes.Normal);
            if (Directory.Exists(_root)) Directory.Delete(_root, true);
        }

        /// <summary>Asserts reviewed Target Drift And Template Drift Are Rejected using isolated fixture state.</summary>
        [Test] public void ReviewedTargetDriftAndTemplateDriftAreRejected()
        {
            string payload = BuildForgeGitAttributes.ApprovedPayload(_root);
            var empty = BuildForgeGitAttributes.TargetSnapshot(_root);
            File.WriteAllText(Target, "User change");
            Assert.Throws<IOException>(() => BuildForgeGitAttributes.InstallReviewed(_root, empty, payload));
            Assert.That(File.ReadAllText(Target), Is.EqualTo("User change"));
            var selected = BuildForgeGitAttributes.TargetSnapshot(_root);
            File.AppendAllText(Template, "\nchanged guidance");
            Assert.Throws<InvalidOperationException>(() => BuildForgeGitAttributes.InstallReviewed(_root, selected, payload));
            Assert.That(File.ReadAllBytes(Target), Is.EqualTo(selected));
        }

        /// <summary>Checks first installation and a no-write repeat with a stable timestamp.</summary>
        [Test]
        public void CreatesOnlyTheApprovedRulesAndRerunsWithoutWriting()
        {
            Assert.That(BuildForgeGitAttributes.Complete(_root, out _), Is.False);
            Assert.That(File.Exists(Target), Is.False, "Verification is read-only.");
            BuildForgeGitAttributes.Install(_root);
            Assert.That(File.ReadAllBytes(Target), Is.EqualTo(new UTF8Encoding(false).GetBytes(Rules.Replace("\n", "\r\n"))));
            Assert.That(BuildForgeGitAttributes.Complete(_root, out _), Is.True);
            DateTime stamp = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);
            File.SetLastWriteTimeUtc(Target, stamp);
            BuildForgeGitAttributes.Install(_root);
            Assert.That(File.GetLastWriteTimeUtc(Target), Is.EqualTo(stamp));
        }

        /// <summary>Checks byte preservation for existing attributes, BOMs, comments and newline styles.</summary>
        /// <param name="contents">Caller-supplied string input selecting the contents for this operation.</param>
        /// <param name="bom">Caller-supplied bool input selecting the bom for this operation.</param>
        [TestCase("", false)]
        [TestCase("* text=auto eol=crlf\r\n# Keep this comment\r\n", false)]
        [TestCase("*.png filter=lfs diff=lfs merge=lfs -text\n", true)]
        [TestCase("# User rule without final newline", false)]
        public void AppendingPreservesTheExactOriginalBytePrefix(string contents, bool bom)
        {
            byte[] original = (bom ? Encoding.UTF8.GetPreamble() : Array.Empty<byte>()).Concat(Encoding.UTF8.GetBytes(contents)).ToArray();
            File.WriteAllBytes(Target, original);
            string untouched = Path.Combine(_root, "User.asset");
            File.WriteAllBytes(untouched, new byte[] { 0, 1, 2, 255 });
            BuildForgeGitAttributes.Install(_root);
            byte[] after = File.ReadAllBytes(Target);
            Assert.That(after.Take(original.Length), Is.EqualTo(original));
            Assert.That(BuildForgeGitAttributes.Complete(_root, out _), Is.True);
            BuildForgeGitAttributes.Install(_root);
            Assert.That(File.ReadAllBytes(Target), Is.EqualTo(after), "Repeat install cannot duplicate the rules.");
            Assert.That(File.ReadAllBytes(untouched), Is.EqualTo(new byte[] { 0, 1, 2, 255 }));
        }

        /// <summary>Checks that the appended FMOD pair supersedes a later blanket CRLF rule.</summary>
        [Test]
        public void LaterBroadOverrideRequiresAFinalPair()
        {
            string earlier = Rules + "* text=auto eol=crlf\n";
            File.WriteAllText(Target, earlier, new UTF8Encoding(false));
            Assert.That(BuildForgeGitAttributes.Complete(_root, out _), Is.False);
            BuildForgeGitAttributes.Install(_root);
            Assert.That(File.ReadAllText(Target), Is.EqualTo(earlier + Rules));
            Assert.That(BuildForgeGitAttributes.Complete(_root, out _), Is.True);
        }

        /// <summary>Checks that trailing comments do not cause duplicate installation.</summary>
        [Test]
        public void CommentsAfterApprovedRulesAreCompleteAndPreserved()
        {
            string contents = Rules + "\n# User note\n";
            File.WriteAllText(Target, contents, new UTF8Encoding(false));
            BuildForgeGitAttributes.Install(_root);
            Assert.That(File.ReadAllText(Target), Is.EqualTo(contents));
        }

        /// <summary>Checks that invalid source metadata or payload never changes the target.</summary>
        /// <param name="failure">Caller-supplied string input selecting the failure for this operation.</param>
        [TestCase("missing")]
        [TestCase("payload")]
        [TestCase("marker")]
        [TestCase("manifest")]
        [TestCase("duplicate")]
        public void InvalidDocumentationCannotModifyOrCreateTheTarget(string failure)
        {
            if (failure == "missing") File.Delete(Template);
            else if (failure == "manifest") File.WriteAllText(Path.Combine(_root, "GeurtsGameForgeCommandments", Geurts.GameForge.God.Editor.CommandmentsPackageRegistry.GetEntryPath(_root)), "Invalid manifest");
            else
            {
                string text = File.ReadAllText(Template);
                if (failure == "payload") text = text.Replace("text eol=lf", "text eol=crlf");
                if (failure == "marker") text = text.Replace("target=\".gitattributes\"", "target=\"Xgitattributes\"");
                if (failure == "duplicate") text = "<!-- GEURTS-GITATTRIBUTES-BEGIN -->\n" + text;
                File.WriteAllText(Template, text, new UTF8Encoding(false));
            }
            Assert.That(() => BuildForgeGitAttributes.Install(_root), Throws.InvalidOperationException);
            Assert.That(File.Exists(Target), Is.False);
            File.WriteAllText(Target, "User content", new UTF8Encoding(false));
            byte[] before = File.ReadAllBytes(Target);
            Assert.That(() => BuildForgeGitAttributes.Install(_root), Throws.InvalidOperationException);
            Assert.That(File.ReadAllBytes(Target), Is.EqualTo(before));
        }

        /// <summary>Checks that binary and UTF-16 input remain untouched.</summary>
        /// <param name="utf16">Caller-supplied bool input selecting the utf16 for this operation.</param>
        [TestCase(false)]
        [TestCase(true)]
        public void UnsupportedTargetEncodingIsPreserved(bool utf16)
        {
            byte[] bytes = utf16 ? Encoding.Unicode.GetBytes("User attributes") : new byte[] { 0xff, 0xfe, 0x80 };
            File.WriteAllBytes(Target, bytes);
            Assert.That(() => BuildForgeGitAttributes.Install(_root), Throws.InvalidOperationException);
            Assert.That(File.ReadAllBytes(Target), Is.EqualTo(bytes));
        }

        /// <summary>Checks actionable failure for occupied or read-only targets.</summary>
        [Test]
        public void BlockingDirectoryAndReadOnlyFileArePreserved()
        {
            Directory.CreateDirectory(Target);
            Assert.That(() => BuildForgeGitAttributes.Install(_root), Throws.TypeOf<IOException>());
            Directory.Delete(Target);
            File.WriteAllText(Target, "User attributes");
            File.SetAttributes(Target, FileAttributes.ReadOnly);
            Assert.That(() => BuildForgeGitAttributes.Install(_root), Throws.TypeOf<UnauthorizedAccessException>());
            Assert.That(File.ReadAllText(Target), Is.EqualTo("User attributes"));
        }

#if UNITY_EDITOR_WIN
        /// <summary>Refuses an append to a reviewed hard link before changing the target or its other filename.</summary>
        [Test]
        public void ReviewedHardLinkedTargetAndItsOtherNameRemainUntouched()
        {
            string alias = Path.Combine(_root, "OriginalAttributes.txt");
            byte[] original = Encoding.UTF8.GetBytes("# User attributes\r\n");
            File.WriteAllBytes(alias, original);
            Assert.That(CreateHardLink(Target, alias, IntPtr.Zero), Is.True, "Fixture could not create an NTFS hard link.");
            byte[] reviewed = BuildForgeGitAttributes.TargetSnapshot(_root);
            string approved = BuildForgeGitAttributes.ApprovedPayload(_root);

            var failure = Assert.Throws<IOException>(() => BuildForgeGitAttributes.InstallReviewed(_root, reviewed, approved));
            Assert.That(failure.Message, Does.Contain("linked .gitattributes"));
            Assert.That(File.ReadAllBytes(Target), Is.EqualTo(original));
            Assert.That(File.ReadAllBytes(alias), Is.EqualTo(original));
        }

        /// <summary>Creates a second name for a fixture file to exercise the actual Windows link count.</summary>
        /// <param name="newPath">The target filename to create.</param>
        /// <param name="existingPath">The original fixture file.</param>
        /// <param name="securityAttributes">Reserved Win32 argument supplied as a null pointer.</param>
        /// <returns>True when Windows created the alias.</returns>
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "CreateHardLinkW")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CreateHardLink(string newPath, string existingPath, IntPtr securityAttributes);
#endif

        /// <summary>Attributes readiness belongs to its own tool and follows explicit local rechecks.</summary>
        [Test] public void RemovingAttributesWithdrawsOwnerReadinessAndReinstallRepairsIt()
        {
            BuildForgeGitAttributes.Install(_root);
            Assert.That(BuildForgeGitAttributes.Complete(_root, out _), Is.True);
            File.Delete(Target);
            Assert.That(BuildForgeGitAttributes.Complete(_root, out _), Is.False);
            BuildForgeGitAttributes.Install(_root);
            Assert.That(BuildForgeGitAttributes.Complete(_root, out _), Is.True);
        }
    }
}

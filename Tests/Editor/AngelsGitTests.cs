// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Threading.Tasks;
using Geurts.GameForge.Angels.Editor;
using NUnit.Framework;
namespace Geurts.GameForge.Angels.Tests
{
    public sealed class AngelsGitTests
    {
        private string _root;
        [SetUp] public void Setup() { _root = Path.Combine(Path.GetTempPath(), "AngelsGit-" + Guid.NewGuid().ToString("N")); foreach (string folder in new[] { "Assets", "Packages", "ProjectSettings" }) Directory.CreateDirectory(Path.Combine(_root, folder)); }
        [TearDown] public void Cleanup() { if (_root != null && _root.StartsWith(Path.GetTempPath(), StringComparison.OrdinalIgnoreCase) && Directory.Exists(_root)) { foreach (var file in Directory.GetFiles(_root, "*", SearchOption.AllDirectories)) File.SetAttributes(file, FileAttributes.Normal); Directory.Delete(_root, true); } }
        [Test] public void InspectionIsReadOnlyAndInitializationHasNoIndexOrRemote()
        {
            var state = AngelsGit.InspectAsync(_root).GetAwaiter().GetResult(); if (!state.ExecutableAvailable) Assert.Ignore(state.Detail);
            Assert.That(state.CanInitialize, Is.True, state.Detail); Assert.That(Directory.Exists(Path.Combine(_root, ".git")), Is.False);
            string message = AngelsGit.InitializeReviewedAsync(_root, "main").GetAwaiter().GetResult(); Assert.That(message, Does.Contain("main"));
            Assert.That(File.ReadAllText(Path.Combine(_root, ".git/HEAD")).Trim(), Is.EqualTo("ref: refs/heads/main"));
            Assert.That(File.Exists(Path.Combine(_root, ".git/index")), Is.False); Assert.That(File.ReadAllText(Path.Combine(_root, ".git/config")), Does.Not.Contain("[remote"));
            Assert.That(Directory.Exists(Path.Combine(_root, ".git/hooks")) ? Directory.GetFiles(Path.Combine(_root, ".git/hooks")).Length : 0, Is.Zero);
            Assert.That((AngelsGit.InspectAsync(_root).GetAwaiter().GetResult()).CanInitialize, Is.False);
            Assert.Throws<InvalidOperationException>(() => AngelsGit.InitializeReviewedAsync(_root, "main").GetAwaiter().GetResult());
        }
        [Test] public void EnclosingRepositoryPreventsNestedInitialization()
        {
            var state = AngelsGit.InspectAsync(_root).GetAwaiter().GetResult(); if (!state.ExecutableAvailable) Assert.Ignore(state.Detail);
            AngelsGit.InitializeReviewedAsync(_root, "main").GetAwaiter().GetResult(); string nested = Path.Combine(_root, "Nested");
            foreach (string folder in new[] { "Assets", "Packages", "ProjectSettings" }) Directory.CreateDirectory(Path.Combine(nested, folder));
            var result = AngelsGit.InspectAsync(nested).GetAwaiter().GetResult(); Assert.That(result.CanInitialize, Is.False); Assert.That(result.Detail, Does.Contain("parent repository"));
            Assert.Throws<InvalidOperationException>(() => AngelsGit.InitializeReviewedAsync(nested, "main").GetAwaiter().GetResult()); Assert.That(Directory.Exists(Path.Combine(nested, ".git")), Is.False);
        }
        [Test] public void InvalidMetadataIsPreservedAndCannotBeInitialized()
        {
            File.WriteAllText(Path.Combine(_root, ".git"), "user metadata"); var state = AngelsGit.InspectAsync(_root).GetAwaiter().GetResult();
            if (!state.ExecutableAvailable) Assert.Ignore(state.Detail);
            Assert.That(state.CanInitialize, Is.False); Assert.That(File.ReadAllText(Path.Combine(_root, ".git")), Is.EqualTo("user metadata"));
        }
    }
}

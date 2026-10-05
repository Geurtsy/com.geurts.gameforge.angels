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
        [Test] public async Task InspectionIsReadOnlyAndInitializationHasNoIndexOrRemote()
        {
            var state = await AngelsGit.InspectAsync(_root); if (!state.ExecutableAvailable) Assert.Ignore(state.Detail);
            Assert.That(state.CanInitialize, Is.True, state.Detail); Assert.That(Directory.Exists(Path.Combine(_root, ".git")), Is.False);
            string message = await AngelsGit.InitializeReviewedAsync(_root, "main"); Assert.That(message, Does.Contain("main"));
            Assert.That(File.ReadAllText(Path.Combine(_root, ".git/HEAD")).Trim(), Is.EqualTo("ref: refs/heads/main"));
            Assert.That(File.Exists(Path.Combine(_root, ".git/index")), Is.False); Assert.That(File.ReadAllText(Path.Combine(_root, ".git/config")), Does.Not.Contain("[remote"));
            Assert.That(Directory.Exists(Path.Combine(_root, ".git/hooks")) ? Directory.GetFiles(Path.Combine(_root, ".git/hooks")).Length : 0, Is.Zero);
            Assert.That((await AngelsGit.InspectAsync(_root)).CanInitialize, Is.False);
            Assert.ThrowsAsync<InvalidOperationException>(async () => await AngelsGit.InitializeReviewedAsync(_root, "main"));
        }
        [Test] public async Task EnclosingRepositoryPreventsNestedInitialization()
        {
            var state = await AngelsGit.InspectAsync(_root); if (!state.ExecutableAvailable) Assert.Ignore(state.Detail);
            await AngelsGit.InitializeReviewedAsync(_root, "main"); string nested = Path.Combine(_root, "Nested");
            foreach (string folder in new[] { "Assets", "Packages", "ProjectSettings" }) Directory.CreateDirectory(Path.Combine(nested, folder));
            var result = await AngelsGit.InspectAsync(nested); Assert.That(result.CanInitialize, Is.False); Assert.That(result.Detail, Does.Contain("parent repository"));
            Assert.ThrowsAsync<InvalidOperationException>(async () => await AngelsGit.InitializeReviewedAsync(nested, "main")); Assert.That(Directory.Exists(Path.Combine(nested, ".git")), Is.False);
        }
        [Test] public async Task InvalidMetadataIsPreservedAndCannotBeInitialized()
        {
            File.WriteAllText(Path.Combine(_root, ".git"), "user metadata"); var state = await AngelsGit.InspectAsync(_root);
            if (!state.ExecutableAvailable) Assert.Ignore(state.Detail);
            Assert.That(state.CanInitialize, Is.False); Assert.That(File.ReadAllText(Path.Combine(_root, ".git")), Is.EqualTo("user metadata"));
        }
    }
}

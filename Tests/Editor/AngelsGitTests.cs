// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Threading.Tasks;
using Geurts.GameForge.Angels.Editor;
using NUnit.Framework;
namespace Geurts.GameForge.Angels.Tests
{
    /// <summary>Exercises Angels Git behavior with isolated inputs and owned fixture cleanup.</summary>
    public sealed class AngelsGitTests
    {
        private string _root;
        /// <summary>Creates isolated fixture inputs and captures state needed for restoration after this test.</summary>
        [SetUp] public void Setup() { _root = Path.Combine(Path.GetTempPath(), "AngelsGit-" + Guid.NewGuid().ToString("N")); foreach (string folder in new[] { "Assets", "Packages", "ProjectSettings" }) Directory.CreateDirectory(Path.Combine(_root, folder)); }
        /// <summary>Restores retained fixture state and removes only resources created by this test.</summary>
        [TearDown] public void Cleanup() { if (_root != null && _root.StartsWith(Path.GetTempPath(), StringComparison.OrdinalIgnoreCase) && Directory.Exists(_root)) { foreach (var file in Directory.GetFiles(_root, "*", SearchOption.AllDirectories)) File.SetAttributes(file, FileAttributes.Normal); Directory.Delete(_root, true); } }
        /// <summary>Asserts inspection Is Read Only And Initialization Has No Index Or Remote using isolated fixture state.</summary>
        [Test] public void InspectionIsReadOnlyAndInitializationHasNoIndexOrRemote()
        {
            var state = AngelsGit.InspectAsync(_root).GetAwaiter().GetResult(); if (!state.ExecutableAvailable) Assert.Ignore(state.Detail);
            Assert.That(state.CanInitialize, Is.True, state.Detail); Assert.That(Directory.Exists(Path.Combine(_root, ".git")), Is.False);
            string message = AngelsGit.InitializeReviewedAsync(_root, "main").GetAwaiter().GetResult(); Assert.That(message, Does.Contain("main"));
            Assert.That(File.ReadAllText(Path.Combine(_root, ".git/HEAD")).Trim(), Is.EqualTo("ref: refs/heads/main"));
            Assert.That(File.Exists(Path.Combine(_root, ".git/index")), Is.False); Assert.That(File.ReadAllText(Path.Combine(_root, ".git/config")), Does.Not.Contain("[remote"));
            Assert.That(Directory.Exists(Path.Combine(_root, ".git/hooks")) ? Directory.GetFiles(Path.Combine(_root, ".git/hooks")).Length : 0, Is.Zero);
            var existing = AngelsGit.InspectAsync(_root).GetAwaiter().GetResult();
            Assert.That(existing.CanInitialize, Is.False);
            Assert.That(existing.Detail, Does.Contain("No initialization is needed."));
            Assert.Throws<InvalidOperationException>(() => AngelsGit.InitializeReviewedAsync(_root, "main").GetAwaiter().GetResult());
        }
        /// <summary>Asserts enclosing Repository Prevents Nested Initialization using isolated fixture state.</summary>
        [Test] public void EnclosingRepositoryPreventsNestedInitialization()
        {
            var state = AngelsGit.InspectAsync(_root).GetAwaiter().GetResult(); if (!state.ExecutableAvailable) Assert.Ignore(state.Detail);
            AngelsGit.InitializeReviewedAsync(_root, "main").GetAwaiter().GetResult(); string nested = Path.Combine(_root, "Nested");
            foreach (string folder in new[] { "Assets", "Packages", "ProjectSettings" }) Directory.CreateDirectory(Path.Combine(nested, folder));
            var result = AngelsGit.InspectAsync(nested).GetAwaiter().GetResult(); Assert.That(result.CanInitialize, Is.False); Assert.That(result.Detail, Does.Contain("parent repository"));
            Assert.Throws<InvalidOperationException>(() => AngelsGit.InitializeReviewedAsync(nested, "main").GetAwaiter().GetResult()); Assert.That(Directory.Exists(Path.Combine(nested, ".git")), Is.False);
        }
        /// <summary>Asserts invalid Metadata Is Preserved And Cannot Be Initialized using isolated fixture state.</summary>
        [Test] public void InvalidMetadataIsPreservedAndCannotBeInitialized()
        {
            File.WriteAllText(Path.Combine(_root, ".git"), "user metadata"); var state = AngelsGit.InspectAsync(_root).GetAwaiter().GetResult();
            if (!state.ExecutableAvailable) Assert.Ignore(state.Detail);
            Assert.That(state.CanInitialize, Is.False); Assert.That(File.ReadAllText(Path.Combine(_root, ".git")), Is.EqualTo("user metadata"));
        }
    }
}

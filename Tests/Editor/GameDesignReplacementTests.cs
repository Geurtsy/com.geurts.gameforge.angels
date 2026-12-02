// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Text;
using Geurts.GameForge.Angels.Editor;
using NUnit.Framework;

namespace Geurts.GameForge.Angels.Tests
{
    /// <summary>Checks bounded Windows replacement retry, expected-byte preservation and failure visibility.</summary>
    public sealed class GameDesignReplacementTests
    {
        private string _root;
        private const string Relative = "Docs/GameDesign/GameDesignManifest.md";
        private static readonly byte[] _prior = Encoding.UTF8.GetBytes("prior user notes");
        private static readonly byte[] _next = Encoding.UTF8.GetBytes("next reviewed routing");
        /// <summary>Creates a unique disposable project containing one existing reviewed destination.</summary>
        [SetUp] public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "GddReplace_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(_root, "Docs/GameDesign"));
            foreach (string folder in new[] { "Assets", "Packages", "ProjectSettings" }) Directory.CreateDirectory(Path.Combine(_root, folder));
            File.WriteAllBytes(Path.Combine(_root, Relative), _prior);
        }
        /// <summary>Removes only the unique owned regular test root after all handles are released.</summary>
        [TearDown] public void TearDown()
        {
            string prefix = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (!Path.GetFullPath(_root).StartsWith(prefix, StringComparison.OrdinalIgnoreCase) || !Path.GetFileName(_root).StartsWith("GddReplace_", StringComparison.Ordinal) || (File.GetAttributes(_root) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Fixture cleanup refused an unexpected root.");
            Directory.Delete(_root, true);
        }
        /// <summary>Two transient 1175 failures preserve the prior bytes and eventually perform one successful replacement.</summary>
        [Test] public void TransientWindows1175RetriesWithFreshGuards()
        {
            int calls = 0, pauses = 0;
            BuildForgeGameDesign.AtomicWrite(_root, Relative, _next, _prior, (source, destination) =>
            {
                Assert.That(File.ReadAllBytes(destination), Is.EqualTo(_prior));
                if (++calls < 3) throw new WindowsFailure(1175);
                File.Replace(source, destination, null);
            }, delay => { Assert.That(delay, Is.EqualTo(20)); pauses++; });
            Assert.That(calls, Is.EqualTo(3)); Assert.That(pauses, Is.EqualTo(2));
            Assert.That(File.ReadAllBytes(Path.Combine(_root, Relative)), Is.EqualTo(_next));
        }
        /// <summary>Persistent 1175 is bounded and visible while unrelated I/O errors receive no retry.</summary>
        [TestCase(1175, 5), TestCase(5, 1)] public void FailurePreservesDestinationAndRemainsVisible(int code, int expectedCalls)
        {
            int calls = 0;
            Assert.Throws<WindowsFailure>(() => BuildForgeGameDesign.AtomicWrite(_root, Relative, _next, _prior,
                (source, destination) => { calls++; throw new WindowsFailure(code); }, delay => { }));
            Assert.That(calls, Is.EqualTo(expectedCalls));
            Assert.That(File.ReadAllBytes(Path.Combine(_root, Relative)), Is.EqualTo(_prior));
            Assert.That(Directory.GetFiles(_root, ".geurts-gdd-import-*.tmp"), Is.Empty);
        }
        /// <summary>A concurrent edit between retries is retained and blocks the next replacement attempt.</summary>
        [Test] public void ChangedBytesBetweenRetriesRejectPromotion()
        {
            int calls = 0; byte[] foreign = Encoding.UTF8.GetBytes("concurrent user edit");
            Assert.Throws<InvalidOperationException>(() => BuildForgeGameDesign.AtomicWrite(_root, Relative, _next, _prior,
                (source, destination) => { calls++; throw new WindowsFailure(1175); }, delay => File.WriteAllBytes(Path.Combine(_root, Relative), foreign)));
            Assert.That(calls, Is.EqualTo(1)); Assert.That(File.ReadAllBytes(Path.Combine(_root, Relative)), Is.EqualTo(foreign));
        }
        /// <summary>Represents a controlled Windows error for replacement failure classification.</summary>
        private sealed class WindowsFailure : IOException
        {
            /// <summary>Encodes an isolated native failure code as the corresponding HRESULT.</summary>
            /// <param name="code">The fixture's Windows error code.</param>
            internal WindowsFailure(int code) { HResult = unchecked((int)0x80070000) | code; }
        }
    }
}

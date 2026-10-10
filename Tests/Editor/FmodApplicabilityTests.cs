// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using NUnit.Framework;

namespace Geurts.GameForge.Angels.Editor.Tests
{
    /// <summary>Checks optional FMOD admission from explicit choice and installed identities without vendor compile references.</summary>
    internal sealed class FmodApplicabilityTests
    {
        /// <summary>Recognizes the released integration identity even without the conventional vendor folder or manual selection.</summary>
        [Test]
        public void PublishedIntegrationAllowsRelocatedVendorWorkflow() => Assert.That(
            AngelsSetupProvider.IsFmodApplicable(false, new[] { "com.geurts.gameforge.audio.fmod" }, false), Is.True);
        /// <summary>Preserves explicit workflow choice when neither integration metadata nor the conventional vendor path is present.</summary>
        [Test]
        public void ExplicitSelectionRemainsSupported() => Assert.That(
            AngelsSetupProvider.IsFmodApplicable(true, Array.Empty<string>(), false), Is.True);
        /// <summary>Preserves the supported conventional vendor-folder observation without making the Audio brick mandatory.</summary>
        [Test]
        public void ConventionalVendorFolderRemainsSupported() => Assert.That(
            AngelsSetupProvider.IsFmodApplicable(false, Array.Empty<string>(), true), Is.True);
        /// <summary>Keeps absent and incorrect package identities outside the FMOD workflow.</summary>
        [Test]
        public void AbsentOrIncorrectIntegrationIsNotApplicable() => Assert.That(
            AngelsSetupProvider.IsFmodApplicable(false, new[] { "com.geurts.gameforge.audio", "com.geurts.gameforge.fmod" }, false), Is.False);
    }
}

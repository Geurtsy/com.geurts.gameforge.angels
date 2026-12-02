// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Threading;
using Geurts.GameForge.Angels.Editor;
using NUnit.Framework;
using UnityEngine;

namespace Geurts.GameForge.Angels.Tests
{
    /// <summary>Measures the real PCM analysis output across supported rates, channel separation and cancellation without playing sound or changing imports.</summary>
    public sealed class AngelsAudioResamplingTests
    {
        /// <summary>Checks in-band tone amplitude, stereo identity and exact output duration after band-limited resampling.</summary>
        /// <param name="rate">Supported source rate of the isolated generated recording.</param>
        [TestCase(8000)] [TestCase(16000)] [TestCase(22050)] [TestCase(24000)] [TestCase(44100)] [TestCase(48000)] [TestCase(96000)] [TestCase(192000)]
        public void InBandStereoToneRetainsGainChannelsAndDuration(int rate)
        {
            int frames = rate / 2; var clip = AudioClip.Create("DBG_Angels_ResamplingFixture", frames, 2, rate, false);
            try
            {
                var input = new float[frames * 2];
                for (int frame = 0; frame < frames; frame++) { input[frame * 2] = (float)(.25 * Math.Sin(2 * Math.PI * 1000 * frame / rate)); input[frame * 2 + 1] = (float)(.5 * Math.Sin(2 * Math.PI * 2000 * frame / rate)); }
                Assert.That(clip.SetData(input, 0), Is.True);
                var packet = AngelsAudioSamples.Encode(clip, CancellationToken.None);
                Assert.That(packet.Wav.Length, Is.EqualTo(44 + 12000 * 2 * 2)); Assert.That(BitConverter.ToInt16(packet.Wav, 22), Is.EqualTo(2)); Assert.That(BitConverter.ToInt32(packet.Wav, 24), Is.EqualTo(24000));
                Assert.That(Amplitude(packet.Wav, 0, 1000), Is.EqualTo(.25).Within(.008)); Assert.That(Amplitude(packet.Wav, 1, 2000), Is.EqualTo(.5).Within(.012));
                Assert.That(Amplitude(packet.Wav, 0, 2000), Is.LessThan(.003)); Assert.That(Amplitude(packet.Wav, 1, 1000), Is.LessThan(.003));
                Assert.That(packet.Coverage, Does.Contain("Full clip").And.Contain(rate == 24000 ? "at the source rate" : "band-limited resampling"));
            }
            finally { UnityEngine.Object.DestroyImmediate(clip); }
        }

        /// <summary>Suppresses an above-output-Nyquist tone at multiple downsampling ratios rather than fabricating a lower-frequency analysis signal.</summary>
        /// <param name="rate">Supported high source rate of the generated recording.</param>
        [TestCase(48000)] [TestCase(96000)] [TestCase(192000)]
        public void HighFrequencySourceDoesNotAliasIntoAnalysisBand(int rate)
        {
            var clip = AudioClip.Create("DBG_Angels_AliasFixture", rate / 2, 2, rate, false);
            try
            {
                var input = new float[rate]; for (int frame = 0; frame < rate / 2; frame++) input[frame * 2] = input[frame * 2 + 1] = (float)(.5 * Math.Sin(2 * Math.PI * 18000 * frame / rate));
                Assert.That(clip.SetData(input, 0), Is.True); var packet = AngelsAudioSamples.Encode(clip, CancellationToken.None);
                Assert.That(Amplitude(packet.Wav, 0, 6000), Is.LessThan(.01)); Assert.That(Amplitude(packet.Wav, 1, 6000), Is.LessThan(.01));
            }
            finally { UnityEngine.Object.DestroyImmediate(clip); }
        }

        /// <summary>Honours caller cancellation before any PCM analysis or encoded packet can be returned.</summary>
        [Test] public void CancelledAnalysisDoesNotReturnAudioEvidence()
        {
            var clip = AudioClip.Create("DBG_Angels_CancelFixture", 24000, 1, 24000, false);
            try { Assert.Throws<OperationCanceledException>(() => AngelsAudioSamples.Encode(clip, new CancellationToken(true))); }
            finally { UnityEngine.Object.DestroyImmediate(clip); }
        }

        /// <summary>Measures the amplitude of one frequency in an interleaved stereo WAV channel.</summary>
        /// <param name="wav">The encoded 24 kHz fixture.</param>
        /// <param name="channel">The zero-based stereo channel.</param>
        /// <param name="frequency">The frequency being measured in hertz.</param>
        /// <returns>The estimated amplitude in normalized PCM units.</returns>
        private static double Amplitude(byte[] wav, int channel, double frequency)
        {
            int frames = (wav.Length - 44) / 4; double real = 0, imaginary = 0;
            for (int frame = 128; frame < frames - 128; frame++) { double sample = BitConverter.ToInt16(wav, 44 + (frame * 2 + channel) * 2) / 32767d, angle = 2 * Math.PI * frequency * frame / 24000; real += sample * Math.Cos(angle); imaginary += sample * Math.Sin(angle); }
            return 2 * Math.Sqrt(real * real + imaginary * imaginary) / (frames - 256);
        }
    }
}

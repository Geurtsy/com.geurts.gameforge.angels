// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Buffers.Binary;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Geurts.GameForge.God.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;
using Object = UnityEngine.Object;

namespace Geurts.GameForge.Angels.Editor
{
    /// <summary>Decodes and encodes bounded audio excerpts on the Editor thread without playback or importer edits.</summary>
    internal static class AngelsAudioSamples
    {
        private const int Rate = 24000;
        private const int WaveHeaderSize = 44;
        private const int ExcerptSeconds = 15;
        private const int ReadBlockFrames = 2048;
        private const int PhaseCount = 128;

        /// <summary>Loads an eligible imported clip or decodes the local source before encoding it.</summary>
        /// <param name="path">The reviewed Unity asset path.</param>
        /// <param name="cancellation">Stops the owned decoder and prevents further PCM extraction.</param>
        /// <returns>A WAV packet and its actual source coverage.</returns>
        internal static async Task<AngelsAudioPacket> ReadAsync(string path, CancellationToken cancellation)
        {
            AngelsAssetMoves.ValidateNamingSource(path);
            var imported = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (!imported) throw new IOException("The audio import is unavailable. Repair it before audio analysis.");
            RequireBounds(imported);
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer != null && importer.defaultSampleSettings.loadType == AudioClipLoadType.DecompressOnLoad && imported.loadState == AudioDataLoadState.Loaded)
                return Encode(imported, cancellation);
            AudioType type;
            switch (Path.GetExtension(path).ToLowerInvariant())
            {
                case ".wav": type = AudioType.WAV; break;
                case ".mp3": type = AudioType.MPEG; break;
                case ".ogg": type = AudioType.OGGVORBIS; break;
                case ".aif": case ".aiff": type = AudioType.AIFF; break;
                default: throw new IOException("This audio format cannot be decoded safely for analysis. Export WAV, MP3, OGG or AIFF, then review again.");
            }
            string absolute = ForgeProjectPaths.SafePath(AngelsOperations.ProjectRoot, path);
            using (var request = UnityWebRequestMultimedia.GetAudioClip(new Uri(absolute).AbsoluteUri, type))
            {
                var handler = (DownloadHandlerAudioClip)request.downloadHandler;
                handler.compressed = false; handler.streamAudio = false;
                AudioClip decoded = null;
                try
                {
                    request.timeout = 30;
                    var operation = request.SendWebRequest(); double limit = EditorApplication.timeSinceStartup + 30;
                    while (!operation.isDone)
                    { cancellation.ThrowIfCancellationRequested(); if (EditorApplication.timeSinceStartup > limit) throw new IOException("Local audio decoding exceeded 30 seconds."); await Task.Yield(); }
                    cancellation.ThrowIfCancellationRequested();
                    if (request.result != UnityWebRequest.Result.Success) throw new IOException("Local audio decoding failed. Repair or export the recording before audio analysis.");
                    decoded = DownloadHandlerAudioClip.GetContent(request); RequireBounds(decoded);
                    if (decoded.loadState != AudioDataLoadState.Loaded) throw new IOException("Decoded audio data is unavailable.");
                    return Encode(decoded, cancellation);
                }
                finally { request.Abort(); if (decoded) Object.DestroyImmediate(decoded); }
            }
        }
        /// <summary>Rejects invalid clips or clips outside the supported decoded PCM envelope.</summary>
        /// <param name="clip">The imported or locally decoded clip.</param>
        private static void RequireBounds(AudioClip clip)
        {
            if (!clip || clip.samples <= 0 || clip.channels < 1 || clip.channels > 8 || clip.frequency < 8000 || clip.frequency > 192000 ||
                (long)clip.samples * clip.channels * sizeof(float) > 256L * 1024 * 1024)
                throw new IOException("Audio decoding requires 1–8 channels, 8–192 kHz and at most 256 MiB of decoded PCM. Split oversized recordings before analysis.");
        }
        /// <summary>Encodes supported PCM to bounded 24 kHz WAV excerpts with explicit source coverage.</summary>
        /// <param name="clip">A loaded clip whose PCM can be read on the Editor thread.</param>
        /// <param name="cancellation">Cancels before or between bounded sample reads.</param>
        /// <returns>A WAV packet describing the included time ranges and channels.</returns>
        internal static AngelsAudioPacket Encode(AudioClip clip, CancellationToken cancellation)
        {
            RequireBounds(clip);
            cancellation.ThrowIfCancellationRequested();

            double duration = (double)clip.samples / clip.frequency;
            bool full = duration <= 45;
            bool nativeRate = clip.frequency == Rate;
            int frames = full ? (nativeRate ? clip.samples : Math.Max(1, (int)Math.Floor(duration * Rate))) : ExcerptSeconds * Rate;
            int channels = Math.Min(clip.channels, 2);
            double[] starts = full ? new[] { 0d } : new[] { 0d, (duration - ExcerptSeconds) / 2, duration - ExcerptSeconds };
            byte[] wave = CreateWave(frames * starts.Length * channels, channels);
            if (nativeRate)
            {
                WriteNativeSamples(clip, frames, starts.Length, channels, wave, cancellation);
                // A midpoint between frames begins at the earlier frame. Report the actual selected ranges.
                if (!full) starts[1] = ((clip.samples - frames) / 2) / (double)Rate;
            }
            else
            {
                WriteResampledSamples(clip, starts, frames, channels, wave, cancellation);
            }

            string ranges = string.Join(", ", Array.ConvertAll(starts, start => start.ToString("F3", CultureInfo.InvariantCulture) + "–" + (start + (double)frames / Rate).ToString("F3", CultureInfo.InvariantCulture) + " seconds"));
            return new AngelsAudioPacket { Wav = wave, Coverage = (full ? "Full clip" : "Partial clip; concatenated start/middle/end excerpts, gaps omitted") + "; source duration " + duration.ToString("F3", CultureInfo.InvariantCulture) + " seconds; source ranges " + ranges +
                "; 24 kHz PCM " + (nativeRate ? "at the source rate; " : "with band-limited resampling; ") + (clip.channels > 2 ? "first two source channels only" : channels + " channel(s)") + ". Do not describe unanalysed gaps or channels." };
        }

        /// <summary>Copies native-rate frames in integer blocks without rounding a timestamp back into a frame index.</summary>
        /// <param name="clip">The loaded 24 kHz source.</param>
        /// <param name="frames">The number of frames per excerpt.</param>
        /// <param name="excerpts">One for a full clip or three for bounded excerpts.</param>
        /// <param name="channels">The number of output channels selected from the source.</param>
        /// <param name="wave">The pre-sized WAV output.</param>
        /// <param name="cancellation">Stops before the next PCM block.</param>
        private static void WriteNativeSamples(AudioClip clip, int frames, int excerpts, int channels, byte[] wave, CancellationToken cancellation)
        {
            int sourceChannels = clip.channels;
            int lastStart = clip.samples - frames;
            var block = new float[Math.Min(frames, ReadBlockFrames) * sourceChannels];
            int outputOffset = WaveHeaderSize;
            for (int excerpt = 0; excerpt < excerpts; excerpt++)
            {
                int firstFrame = excerpt * lastStart / 2;
                for (int frame = 0; frame < frames; frame += ReadBlockFrames)
                {
                    cancellation.ThrowIfCancellationRequested();
                    int count = Math.Min(ReadBlockFrames, frames - frame);
                    // Limit the final read to the excerpt so Unity never wraps it to the start of the clip.
                    if (!clip.GetData(block.AsSpan(0, count * sourceChannels), firstFrame + frame))
                        throw new IOException("Audio PCM could not be read. No audio request was sent.");
                    for (int source = 0; source < count * sourceChannels; source += sourceChannels)
                    {
                        for (int channel = 0; channel < channels; channel++)
                        {
                            float sample = block[source + channel];
                            if (float.IsNaN(sample) || float.IsInfinity(sample)) throw new IOException("Audio PCM contains invalid samples.");
                            WriteSample(wave, ref outputOffset, sample);
                        }
                    }
                }
            }
        }

        /// <summary>Applies the band-limited filter for other source rates and writes PCM directly into the WAV.</summary>
        /// <param name="clip">The loaded source clip.</param>
        /// <param name="starts">Source start times in seconds.</param>
        /// <param name="frames">The number of output frames in each excerpt.</param>
        /// <param name="channels">The number of output channels selected from the source.</param>
        /// <param name="wave">The pre-sized WAV output.</param>
        /// <param name="cancellation">Stops between bounded groups of output frames.</param>
        private static void WriteResampledSamples(AudioClip clip, double[] starts, int frames, int channels, byte[] wave, CancellationToken cancellation)
        {
            int sourceFrames = clip.samples;
            int sourceChannels = clip.channels;
            int frequency = clip.frequency;
            double ratio = (double)frequency / Rate;
            int radius = (int)Math.Ceiling(16 * Math.Max(1, ratio));
            var weights = new double[PhaseCount, radius * 2 + 1];
            double cutoff = 0.45 / Math.Max(1, ratio);
            // Precompute the windowed-sinc weights once for each fractional phase.
            for (int phase = 0; phase < PhaseCount; phase++)
            {
                double sum = 0, fraction = (double)phase / PhaseCount;
                for (int tap = -radius; tap <= radius; tap++)
                {
                    double distance = tap - fraction;
                    double weight = Math.Abs(distance) >= radius ? 0 : (Math.Abs(distance) < 1e-12 ? 2 * cutoff : Math.Sin(2 * Math.PI * cutoff * distance) / (Math.PI * distance)) * (0.5 + 0.5 * Math.Cos(Math.PI * distance / radius));
                    weights[phase, tap + radius] = weight; sum += weight;
                }
                for (int tap = 0; tap < radius * 2 + 1; tap++) weights[phase, tap] /= sum;
            }

            int blockFrames = Math.Min(sourceFrames, ReadBlockFrames + 2 * radius + 2);
            var block = new float[blockFrames * sourceChannels];
            int outputOffset = WaveHeaderSize;
            foreach (double excerptStart in starts)
            {
                int cachedStart = -1;
                for (int frame = 0; frame < frames; frame++)
                {
                    if ((frame & (ReadBlockFrames - 1)) == 0) cancellation.ThrowIfCancellationRequested();
                    double position = (excerptStart + (double)frame / Rate) * frequency;
                    int sourceFrame = Math.Min(sourceFrames - 1, (int)position);
                    int phase = Math.Min(PhaseCount - 1, (int)((position - Math.Floor(position)) * PhaseCount));
                    int start = Math.Max(0, Math.Min(sourceFrames - blockFrames, sourceFrame / ReadBlockFrames * ReadBlockFrames - radius));
                    if (cachedStart != start)
                    {
                        if (!clip.GetData(block, start)) throw new IOException("Audio PCM could not be read. No audio request was sent.");
                        cachedStart = start;
                    }
                    for (int channel = 0; channel < channels; channel++)
                    {
                        double value = 0;
                        for (int tap = -radius; tap <= radius; tap++)
                        {
                            int selected = Math.Max(0, Math.Min(sourceFrames - 1, sourceFrame + tap));
                            float sample = block[(selected - start) * sourceChannels + channel];
                            if (float.IsNaN(sample) || float.IsInfinity(sample)) throw new IOException("Audio PCM contains invalid samples.");
                            value += sample * weights[phase, tap + radius];
                        }
                        WriteSample(wave, ref outputOffset, value);
                    }
                }
            }
        }

        /// <summary>Clamps and writes a single signed PCM sample in little-endian WAV order.</summary>
        /// <param name="wave">The pre-sized WAV output.</param>
        /// <param name="offset">The byte offset advanced by one sample.</param>
        /// <param name="value">A finite PCM value before quantization.</param>
        private static void WriteSample(byte[] wave, ref int offset, double value)
        {
            short sample = (short)Math.Round(Math.Max(-1, Math.Min(1, value)) * 32767);
            BinaryPrimitives.WriteInt16LittleEndian(wave.AsSpan(offset), sample);
            offset += sizeof(short);
        }

        /// <summary>Allocates the exact payload size and writes the fixed 16-bit PCM RIFF header.</summary>
        /// <param name="samples">The total number of interleaved samples.</param>
        /// <param name="channels">The output channel count.</param>
        /// <returns>The pre-sized little-endian WAV buffer.</returns>
        private static byte[] CreateWave(int samples, int channels)
        {
            int dataSize = checked(samples * sizeof(short));
            var wave = new byte[checked(WaveHeaderSize + dataSize)];
            Encoding.ASCII.GetBytes("RIFF", 0, 4, wave, 0);
            BinaryPrimitives.WriteInt32LittleEndian(wave.AsSpan(4), wave.Length - 8);
            Encoding.ASCII.GetBytes("WAVEfmt ", 0, 8, wave, 8);
            BinaryPrimitives.WriteInt32LittleEndian(wave.AsSpan(16), 16);
            BinaryPrimitives.WriteInt16LittleEndian(wave.AsSpan(20), 1);
            BinaryPrimitives.WriteInt16LittleEndian(wave.AsSpan(22), (short)channels);
            BinaryPrimitives.WriteInt32LittleEndian(wave.AsSpan(24), Rate);
            BinaryPrimitives.WriteInt32LittleEndian(wave.AsSpan(28), Rate * channels * sizeof(short));
            BinaryPrimitives.WriteInt16LittleEndian(wave.AsSpan(32), (short)(channels * sizeof(short)));
            BinaryPrimitives.WriteInt16LittleEndian(wave.AsSpan(34), 16);
            Encoding.ASCII.GetBytes("data", 0, 4, wave, 36);
            BinaryPrimitives.WriteInt32LittleEndian(wave.AsSpan(40), dataSize);
            return wave;
        }

        /// <summary>Packages interleaved signed PCM, including synthetic connection-test samples.</summary>
        /// <param name="samples">The already quantized 24 kHz samples.</param>
        /// <param name="channels">The interleaved channel count.</param>
        /// <returns>A complete little-endian WAV file.</returns>
        internal static byte[] Wave(short[] samples, int channels)
        {
            byte[] wave = CreateWave(samples.Length, channels);
            for (int index = 0; index < samples.Length; index++)
                BinaryPrimitives.WriteInt16LittleEndian(wave.AsSpan(WaveHeaderSize + index * sizeof(short)), samples[index]);
            return wave;
        }

        /// <summary>Generates the bounded tone for the explicitly reviewed connection test.</summary>
        /// <returns>A short mono packet with no project audio.</returns>
        internal static AngelsAudioPacket SyntheticTone()
        {
            var samples = new short[Rate / 2];
            for (int i = 0; i < samples.Length; i++) samples[i] = (short)(Math.Sin(i * 2 * Math.PI * 440 / Rate) * 3000);
            return new AngelsAudioPacket { Wav = Wave(samples, 1), Coverage = "Full half-second synthetic connection-test tone; no project data." };
        }
    }
}

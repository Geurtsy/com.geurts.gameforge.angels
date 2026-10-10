// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Geurts.GameForge.God.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;
using Object = UnityEngine.Object;

namespace Geurts.GameForge.Angels.Editor
{
    // Decoding and PCM reads stay on the Editor thread. This never changes the importer or plays sound.
    internal static class AngelsAudioSamples
    {
        private const int Rate = 24000;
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
        private static void RequireBounds(AudioClip clip)
        {
            if (!clip || clip.samples <= 0 || clip.channels < 1 || clip.channels > 8 || clip.frequency < 8000 || clip.frequency > 192000 ||
                (long)clip.samples * clip.channels * sizeof(float) > 256L * 1024 * 1024)
                throw new IOException("Audio decoding requires 1–8 channels, 8–192 kHz and at most 256 MiB of decoded PCM. Split oversized recordings before analysis.");
        }
        internal static AngelsAudioPacket Encode(AudioClip clip, CancellationToken cancellation)
        {
            RequireBounds(clip); cancellation.ThrowIfCancellationRequested();
            double duration = (double)clip.samples / clip.frequency;
            double[] starts = duration <= 45 ? new[] { 0d } : new[] { 0d, (duration - 15) / 2, duration - 15 };
            double length = duration <= 45 ? duration : 15;
            int frames = Math.Max(1, (int)Math.Floor(length * Rate)), channels = Math.Min(clip.channels, 2);
            var samples = new short[frames * starts.Length * channels];
            double ratio = (double)clip.frequency / Rate;
            int radius = clip.frequency == Rate ? 0 : (int)Math.Ceiling(16 * Math.Max(1, ratio));
            const int phases = 128;
            var weights = new double[phases, radius * 2 + 1];
            double cutoff = 0.45 / Math.Max(1, ratio);
            for (int phase = 0; phase < phases && radius > 0; phase++)
            {
                double sum = 0, fraction = (double)phase / phases;
                for (int tap = -radius; tap <= radius; tap++)
                {
                    double distance = tap - fraction;
                    double weight = Math.Abs(distance) >= radius ? 0 : (Math.Abs(distance) < 1e-12 ? 2 * cutoff : Math.Sin(2 * Math.PI * cutoff * distance) / (Math.PI * distance)) * (0.5 + 0.5 * Math.Cos(Math.PI * distance / radius));
                    weights[phase, tap + radius] = weight; sum += weight;
                }
                for (int tap = 0; tap < radius * 2 + 1; tap++) weights[phase, tap] /= sum;
            }
            var block = new float[Math.Min(clip.samples, 2048 + 2 * radius + 2) * clip.channels]; int cachedStart = -1;
            for (int excerpt = 0; excerpt < starts.Length; excerpt++)
            {
                cachedStart = -1;
                for (int frame = 0; frame < frames; frame++)
                {
                    if ((frame & 2047) == 0) cancellation.ThrowIfCancellationRequested();
                    double position = (starts[excerpt] + (double)frame / Rate) * clip.frequency;
                    int sourceFrame = Math.Min(clip.samples - 1, (int)position);
                    int phase = Math.Min(phases - 1, (int)((position - Math.Floor(position)) * phases));
                    int start = Math.Max(0, Math.Min(clip.samples - block.Length / clip.channels, sourceFrame / 2048 * 2048 - radius));
                    if (cachedStart != start)
                    { if (!clip.GetData(block, start)) throw new IOException("Audio PCM could not be read. No audio request was sent."); cachedStart = start; }
                    for (int channel = 0; channel < channels; channel++)
                    {
                        double value = 0;
                        for (int tap = -radius; tap <= radius; tap++)
                        {
                            int selected = Math.Max(0, Math.Min(clip.samples - 1, sourceFrame + tap));
                            float sample = block[(selected - start) * clip.channels + channel];
                            if (float.IsNaN(sample) || float.IsInfinity(sample)) throw new IOException("Audio PCM contains invalid samples.");
                            value += sample * (radius == 0 ? 1 : weights[phase, tap + radius]);
                        }
                        samples[(excerpt * frames + frame) * channels + channel] = (short)Math.Round(Math.Max(-1, Math.Min(1, value)) * 32767);
                    }
                }
            }
            string ranges = string.Join(", ", Array.ConvertAll(starts, start => start.ToString("F3", CultureInfo.InvariantCulture) + "–" + (start + (double)frames / Rate).ToString("F3", CultureInfo.InvariantCulture) + " seconds"));
            return new AngelsAudioPacket { Wav = Wave(samples, channels), Coverage = (duration <= 45 ? "Full clip" : "Partial clip; concatenated start/middle/end excerpts, gaps omitted") + "; source duration " + duration.ToString("F3", CultureInfo.InvariantCulture) + " seconds; source ranges " + ranges +
                "; 24 kHz PCM with band-limited resampling; " + (clip.channels > 2 ? "first two source channels only" : channels + " channel(s)") + ". Do not describe unanalysed gaps or channels." };
        }
        internal static byte[] Wave(short[] samples, int channels)
        {
            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); writer.Write(36 + samples.Length * 2);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); writer.Write(16); writer.Write((short)1); writer.Write((short)channels);
                writer.Write(Rate); writer.Write(Rate * channels * 2); writer.Write((short)(channels * 2)); writer.Write((short)16);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("data")); writer.Write(samples.Length * 2);
                foreach (short sample in samples) writer.Write(sample); return stream.ToArray();
            }
        }
        internal static AngelsAudioPacket SyntheticTone()
        {
            var samples = new short[Rate / 2];
            for (int i = 0; i < samples.Length; i++) samples[i] = (short)(Math.Sin(i * 2 * Math.PI * 440 / Rate) * 3000);
            return new AngelsAudioPacket { Wav = Wave(samples, 1), Coverage = "Full half-second synthetic connection-test tone; no project data." };
        }
    }
}

// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Geurts.GameForge.God.Editor;

namespace Geurts.GameForge.Angels.Editor
{
    /// <summary>Read-only readiness and exact scope of the local documents shared by Codex naming.</summary>
    public sealed class AngelsCodexContextStatus
    {
        public bool Ready { get; internal set; }
        public string CommandmentsVersion { get; internal set; }
        public string PrimaryDocument { get; internal set; }
        public int DocumentCount { get; internal set; }
        public int Utf8Bytes { get; internal set; }
        public string Detail { get; internal set; }
        /// <summary>Returns the inspected context detail without reading or sending another document.</summary>
        /// <returns>The readiness detail and remedy.</returns>
        public override string ToString() => Detail;
    }

    /// <summary>Carries one explicitly permitted document path and full prompt text.</summary>
    [Serializable] internal sealed class AngelsCodexDocument
    {
        public string Path, Text;
    }
    /// <summary>Retains the admitted prompt documents, exact content identity and visible readiness.</summary>
    internal sealed class AngelsCodexProjectSnapshot
    {
        internal AngelsCodexDocument[] Commandments, GameDesign;
        internal string Identity;
        internal AngelsCodexContextStatus Status;
    }

    // This task selects existing manifest owners, not arbitrary links, scripts or a recursive project scan.
    /// <summary>Assembles reviewed Commandments and primary design context for detached naming requests.</summary>
    internal static class AngelsCodexProjectContext
    {
        internal const int MaximumContextBytes = 512 * 1024;
        internal const int MaximumDocumentBytes = 256 * 1024;
        internal const int MaximumPromptBytes = 1024 * 1024;
        private static readonly string[] _documents =
        {
            "GeurtsTechniques/GeurtsTechnicalTechnique.md",
            "GeurtsTechniques/GeurtsNamingTechnique.md",
            "GeurtsTechniques/GeurtsBrickContract.md", "GeurtsTechniques/GeurtsBrickCatalogue.json",
            "GeurtsTechniques/GeurtsForgeSetupTechnique.md", "GeurtsTechniques/GeurtsForgeSetupContract.json",
            "GeurtsTechniques/GeurtsGameForgeAutomationTechnique.md",
            "GeurtsTechniques/GeurtsFolderStructureTechnique.md",
            "GeurtsTechniques/GeurtsGameDesignDocumentationTechnique.md"
        };
        /// <summary>Reads a managed JSON document's declared content version.</summary>
        [Serializable] private sealed class PackageVersion { public string packageVersion = null; }
        /// <summary>Represents the document-only part of the bounded JSON naming prompt.</summary>
        [Serializable] private sealed class SharedDocuments { public AngelsCodexDocument[] Commandments, GameDesignDocuments; }

        private static AngelsCodexProjectSnapshot _parsed;
        /// <summary>Clones mutable prompt and status records before returning the validated snapshot.</summary>
        /// <param name="source">The cached document snapshot.</param>
        /// <returns>A detached copy safe for the requesting tool.</returns>
        private static AngelsCodexProjectSnapshot Copy(AngelsCodexProjectSnapshot source) => new AngelsCodexProjectSnapshot
        {
            Identity = source.Identity,
            Commandments = source.Commandments.Select(document => new AngelsCodexDocument { Path = document.Path, Text = document.Text }).ToArray(),
            GameDesign = source.GameDesign.Select(document => new AngelsCodexDocument { Path = document.Path, Text = document.Text }).ToArray(),
            Status = new AngelsCodexContextStatus { Ready = source.Status.Ready, CommandmentsVersion = source.Status.CommandmentsVersion, PrimaryDocument = source.Status.PrimaryDocument,
                DocumentCount = source.Status.DocumentCount, Utf8Bytes = source.Status.Utf8Bytes, Detail = source.Status.Detail }
        };

        /// <summary>Validates and fingerprints the current local guidance, manifest and selected design document.</summary>
        /// <returns>A detached snapshot of the exact admitted naming context.</returns>
        internal static AngelsCodexProjectSnapshot Capture()
        {
            var foundation = CommandmentsIntegration.InspectLocalFoundation();
            if (!foundation.Ready) throw new InvalidOperationException(foundation.Reason);
            var source = new Dictionary<string, string>(StringComparer.Ordinal);
            var identity = new StringBuilder("project_context_v2\n");
            int size = 0;
            var registry = CommandmentsPackageRegistry.Read(AngelsOperations.ProjectRoot);
            string[] documents = (registry.EntryRelativePath == CommandmentsPackageRegistry.EntryPath
                ? new[] { CommandmentsPackageRegistry.EntryPath } : new[] { "AI_READ_FIRST.md", "GeurtsTechniqueManifest.md" }).Concat(_documents).ToArray();
            // The selected entry precedes subject documents. Every raw registry source participates in review identity.
            foreach (string path in documents)
            {
                byte[] bytes = CommandmentsIntegration.ReadLocalBytes(path);
                if (bytes.Length > MaximumDocumentBytes) throw new InvalidOperationException("A Commandments naming document exceeds 256 KiB: " + path + ". Reduce its size before reviewing enablement; context is never truncated.");
                string text;
                try { text = new UTF8Encoding(false, true).GetString(bytes).TrimStart('\ufeff'); }
                catch (DecoderFallbackException error) { throw new InvalidOperationException("Commandments context must be valid UTF-8: " + path, error); }
                if (string.IsNullOrWhiteSpace(text) || text.Any(character => char.IsControl(character) && character != '\r' && character != '\n' && character != '\t'))
                    throw new InvalidOperationException("Commandments naming context is empty or contains binary data: " + path);
                source.Add(path, text); size += bytes.Length;
                identity.Append(path).Append(':').Append(AngelsCodexNaming.BytesHash(bytes)).Append('\n');
            }
            string version = VersionOf(source[registry.EntryRelativePath]);
            if (!Version.TryParse(version, out var parsed) || parsed < new Version(0, 59, 0) || registry.PackageVersion != version)
                throw new InvalidOperationException("Update local Commandments to 0.59.0 or newer for project-aware Codex naming. The selected entry and registry must agree.");
            foreach (string path in registry.SourcePaths.Where(path => !source.ContainsKey(path)))
            {
                byte[] bytes = CommandmentsIntegration.ReadLocalBytes(path);
                if (bytes.Length > MaximumDocumentBytes) throw new InvalidOperationException("The naming registry exceeds the 256 KiB document bound.");
                identity.Append(path).Append(':').Append(AngelsCodexNaming.BytesHash(bytes)).Append('\n');
            }
            foreach (string path in documents)
            {
                string actual = path.EndsWith(".json", StringComparison.Ordinal) ? UnityEngine.JsonUtility.FromJson<PackageVersion>(source[path])?.packageVersion : VersionOf(source[path]);
                if (registry.GetVersion(path) != actual || path.EndsWith(".json", StringComparison.Ordinal) && actual != version)
                    throw new InvalidOperationException("The Commandments manifest and naming document version disagree: " + path + ". Repair the complete local Commandments copy.");
            }
            string registryMetadata = registry.UsesJsonRegistry ? registry.GetSelectedMetadataJson(documents) : null;
            if (registryMetadata != null) size += Encoding.UTF8.GetByteCount(registryMetadata);
            var primary = BuildForgeGameDesign.ReadPrimaryContext(AngelsOperations.ProjectRoot, MaximumDocumentBytes);
            identity.Append(primary.Identity); size += Encoding.UTF8.GetByteCount(primary.ManifestText) + Encoding.UTF8.GetByteCount(primary.Text);
            if (size > MaximumContextBytes) throw new InvalidOperationException("Commandments and primary game-design context exceed 512 KiB. Reduce the primary document or guidance size before reviewing enablement; no partial context is sent.");
            string fingerprint = AngelsCodexNaming.TextHash(identity.ToString());
            // Every capture still checks regular paths, complete raw bytes, versions and the primary pointer.
            // Reuse only parsed audience text and encoded-size validation for the exact same byte identity.
            if (_parsed?.Identity == fingerprint) return Copy(_parsed);
            var selectedDocuments = documents.Select(path => new AngelsCodexDocument
            {
                Path = "GeurtsGameForgeCommandments/" + path,
                Text = path == CommandmentsPackageRegistry.EntryPath || path == "AI_READ_FIRST.md" || path == "GeurtsTechniqueManifest.md" || path.EndsWith(".json", StringComparison.Ordinal) ? source[path] : GameUseText(source[path])
            }).ToList();
            if (registryMetadata != null) selectedDocuments.Add(new AngelsCodexDocument
            { Path = "GeurtsGameForgeCommandments/" + CommandmentsPackageRegistry.RegistryPath, Text = registryMetadata });
            var commandments = selectedDocuments.ToArray();
            var status = new AngelsCodexContextStatus { Ready = true, CommandmentsVersion = version, PrimaryDocument = primary.Path,
                DocumentCount = commandments.Length + 2, Utf8Bytes = size,
                Detail = "Commandments " + version + " and primary game design: " + primary.Path + ". " + (commandments.Length + 2) + " documents, " + size + " bytes of context. Only the registered primary is read; supporting documents are not scanned." };
            var design = new[] { new AngelsCodexDocument { Path = BuildForgeGameDesign.ManifestPath, Text = primary.ManifestText },
                new AngelsCodexDocument { Path = primary.Path, Text = primary.Text } };
            // Reserve 32 KiB for the bounded asset fields, additional notes and fixed request instructions.
            if (Encoding.UTF8.GetByteCount(UnityEngine.JsonUtility.ToJson(new SharedDocuments { Commandments = commandments, GameDesignDocuments = design })) > MaximumPromptBytes - 32768)
                throw new InvalidOperationException("Encoded document context exceeds the 1 MiB prompt bound. Reduce the document size before reviewing enablement; context is never truncated.");
            _parsed = new AngelsCodexProjectSnapshot { Commandments = commandments, Identity = fingerprint, Status = status, GameDesign = design };
            return Copy(_parsed);
        }

        /// <summary>Reads the unique supported version declaration from a local Markdown technique.</summary>
        /// <param name="text">The admitted decoded guidance.</param>
        /// <returns>The version text when the declaration is unique.</returns>
        private static string VersionOf(string text)
        {
            var matches = Regex.Matches(text, @"(?m)^\*\*Version:\*\* (?<value>\d+\.\d+\.\d+)\r?$");
            return matches.Count == 1 ? matches[0].Groups["value"].Value : null;
        }

        // Whole-document GameUse reading preserves fenced examples and excludes human/maintainer sections.
        // Invalid scopes fail closed rather than accidentally sharing content excluded by the manifest.
        /// <summary>Keeps the selected game-use guidance while preserving literal examples in Markdown fences.</summary>
        /// <param name="text">The guidance file with its audience markers.</param>
        /// <returns>The text admitted for the naming prompt.</returns>
        internal static string GameUseText(string text)
        {
            var result = new StringBuilder(); string audience = "AI-READ", section = null;
            char fence = '\0'; int fenceSize = 0; bool first = true;
            foreach (string line in text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
            {
                var marker = Regex.Match(line, @"^ {0,3}(`{3,}|~{3,})(.*)$");
                if (fence != '\0')
                {
                    if ((section ?? audience) == "AI-READ") result.AppendLine(line);
                    if (marker.Success && marker.Groups[1].Value[0] == fence && marker.Groups[1].Length >= fenceSize && string.IsNullOrWhiteSpace(marker.Groups[2].Value)) fence = '\0';
                    continue;
                }
                if (marker.Success)
                {
                    fence = marker.Groups[1].Value[0]; fenceSize = marker.Groups[1].Length;
                    if ((section ?? audience) == "AI-READ") result.AppendLine(line);
                    first = false; continue;
                }
                var tag = Regex.Match(line, @"^<!-- GEURTS-(?<kind>AUDIENCE:|SECTION:BEGIN) (?<value>AI-READ|HUMAN-ONLY|FORGE-DEVELOPMENT-ONLY) -->$");
                if (tag.Success)
                {
                    if (tag.Groups["kind"].Value == "AUDIENCE:")
                    {
                        if (!first || section != null) throw new InvalidOperationException("Invalid Commandments audience marker.");
                        audience = tag.Groups["value"].Value;
                    }
                    else
                    {
                        if (section != null) throw new InvalidOperationException("Nested Commandments audience sections are not supported.");
                        section = tag.Groups["value"].Value;
                    }
                    first = false; continue;
                }
                if (line == "<!-- GEURTS-SECTION:END -->")
                {
                    if (section == null) throw new InvalidOperationException("Unmatched Commandments audience section.");
                    section = null; first = false; continue;
                }
                if (line.Contains("<!-- GEURTS-AUDIENCE") || line.Contains("<!-- GEURTS-SECTION")) throw new InvalidOperationException("Malformed Commandments audience marker.");
                if (!string.IsNullOrWhiteSpace(line)) first = false;
                if ((section ?? audience) == "AI-READ") result.AppendLine(line);
            }
            if (section != null || fence != '\0') throw new InvalidOperationException("Unclosed Commandments section or Markdown fence.");
            return result.ToString();
        }
    }
}

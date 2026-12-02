// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Geurts.GameForge.God.Editor;

namespace Geurts.GameForge.Angels.Editor
{
    /// <summary>Independent local documentation/routing assessment; inspection never installs a guide.</summary>
    public sealed class CodexRootGuideStatus
    {
        public bool DocumentationReady { get; internal set; }
        public string RoutingState { get; internal set; }
        public string Target { get; internal set; }
        public string Detail { get; internal set; }
    }
    /// <summary>Renders and explicitly installs portable guide blocks while preserving unowned user bytes and legacy identities.</summary>
    internal static class PortableCodexGuide
    {
        private const string End = "<!-- GEURTS-CODEX-ROOT:END -->";
        private static readonly UTF8Encoding _utf8 = new UTF8Encoding(false, true);
        /// <summary>Reports local authority readiness and the independent portable guide state without writing.</summary>
        /// <param name="root">Explicit project root to inspect.</param>
        /// <returns>The verification outcome and actionable detail.</returns>
        internal static CodexRootGuideStatus Inspect(string root)
        {
            var status = new CodexRootGuideStatus { RoutingState = "unknown", Target = Path.Combine(root, "AGENTS.md"), Detail = "" };
            try
            {
                string block = Load(root, out string templateVersion);
                status.DocumentationReady = true;
                string target = CodexGuideInstaller.ValidateDestination(root, status.Target);
                byte[] existing = ReadTarget(target);
                byte[] merged = Render(root, existing, block, templateVersion);
                status.RoutingState = existing == null ? "missing" : existing.SequenceEqual(merged) ? "ready" : "needs_update";
                status.Detail = status.RoutingState == "ready" ? "Portable root routing verified independently of foundation readiness." : "Explicit installation can add/update the managed block while retaining user instructions.";
            }
            catch (Exception error) { status.RoutingState = status.DocumentationReady ? "conflict" : "unavailable"; status.Detail = error.GetBaseException().Message; }
            return status;
        }
        /// <summary>Loads the registered portable template and renders only the approved managed change.</summary>
        /// <param name="root">Explicit project root supplying the installed documentation.</param>
        /// <param name="existing">Original target bytes, or null when missing.</param>
        /// <returns>The complete proposed guide bytes.</returns>
        internal static byte[] Render(string root, byte[] existing)
        {
            string block = Load(root, out string templateVersion);
            return Render(root, existing, block, templateVersion);
        }

        /// <summary>Merges a validated template with the selected target while preserving unowned bytes.</summary>
        /// <param name="root">Explicit project root for recognizing historical guide templates.</param>
        /// <param name="existing">Original target bytes, or null when the guide is absent.</param>
        /// <param name="block">Validated portable template body.</param>
        /// <param name="templateVersion">Mounted template version for the managed region.</param>
        /// <returns>The merged UTF-8 bytes.</returns>
        private static byte[] Render(string root, byte[] existing, string block, string templateVersion)
        {
            string text = existing == null ? "" : _utf8.GetString(existing);
            string newline = text.Contains("\r\n") || !text.Contains("\n") ? "\r\n" : "\n";
            block = ("<!-- GEURTS-CODEX-ROOT:BEGIN version=\"" + templateVersion + "\" -->\n" + block.TrimEnd('\n') + "\n" + End).Replace("\n", newline);
            int starts = Regex.Matches(text, "GEURTS-CODEX-ROOT:BEGIN").Count;
            int ends = Regex.Matches(text, "GEURTS-CODEX-ROOT:END").Count;
            if (starts == 0 && ends == 0)
            {
                // Ordinary root instructions do not require reading or rendering either selected-folder guide.
                if (HasUnmanagedRoute(text))
                {
                    string normalized = text.TrimStart('\uFEFF').Replace("\r\n", "\n").TrimEnd('\n');
                    if (!MatchesGeneratedGuide(normalized, CodexGuideInstaller.Load(root)) &&
                        !MatchesGeneratedGuide(normalized, CodexGuideInstaller.LoadLegacy(root)))
                        throw new InvalidDataException("An unmanaged Commandments route already exists. Reconcile that route manually before installing the portable block; all existing instructions were preserved.");
                    text = text.StartsWith("\uFEFF", StringComparison.Ordinal) ? "\uFEFF" : "";
                }
                return _utf8.GetBytes(text + (text.Length == 0 || text == "\uFEFF" ? "" : text.EndsWith(newline, StringComparison.Ordinal) ? newline : newline + newline) + block + newline);
            }
            if (starts != 1 || ends != 1) throw new InvalidDataException("Duplicate or incomplete portable guide markers; existing guide preserved.");
            var match = Regex.Match(text, @"(?m)(?<![^\n\uFEFF])<!-- GEURTS-CODEX-ROOT:BEGIN version=""(?<version>1\.[012]\.0)"" -->\r?\n(?<body>[\s\S]*?)^" + Regex.Escape(End) + @"(?=\r?$)");
            if (!match.Success) throw new InvalidDataException("Unsupported or malformed portable guide block; existing guide preserved.");
            if (match.Groups["version"].Value != templateVersion)
            {
                string technique = _utf8.GetString(CommandmentsIntegration.ReadLocalBytes(root, CodexGuideInstaller.TechniquePath)).Replace("\r\n", "\n");
                string previousVersion = match.Groups["version"].Value;
                string marker = previousVersion == "1.1.0" ? "GEURTS-CODEX-LEGACY-SINGLE-ROOT-TEMPLATE" : "GEURTS-CODEX-LEGACY-ROOT-TEMPLATE";
                var legacy = Regex.Matches(technique, @"(?m)^<!-- " + marker + @":BEGIN version=""" + Regex.Escape(previousVersion) + @""" -->\n```markdown\n(?<body>[\s\S]*?)^```\n<!-- " + marker + @":END -->$");
                if ((templateVersion != "1.1.0" && templateVersion != "1.2.0") || legacy.Count != 1 || match.Groups["body"].Value.Replace("\r\n", "\n").TrimEnd('\n') != legacy[0].Groups["body"].Value.TrimEnd('\n'))
                    throw new InvalidDataException("Modified or unsupported historical portable guide; existing instructions preserved.");
            }
            string outside = text.Substring(0, match.Index) + text.Substring(match.Index + match.Length);
            if (HasUnmanagedRoute(outside))
                throw new InvalidDataException("A conflicting unmanaged route exists outside the managed block; all instructions were preserved for manual reconciliation.");
            return _utf8.GetBytes(text.Substring(0, match.Index) + block + text.Substring(match.Index + match.Length));
        }
        /// <summary>Reviews and atomically installs the portable block, preserving instructions outside it.</summary>
        /// <param name="root">Explicit project root containing the only writable guide.</param>
        /// <param name="confirm">Cancel-default confirmation for the reviewed target and route.</param>
        /// <returns>True for a verified installation or existing match, or false when cancelled.</returns>
        internal static bool Install(string root, Func<string, bool> confirm)
        {
            string target = CodexGuideInstaller.ValidateDestination(root, Path.Combine(root, "AGENTS.md"));
            byte[][] guidance = Snapshot(root);
            byte[] expected = ReadTarget(target);
            byte[] payload = Render(root, expected);
            if (payload.Length > 4 * 1024 * 1024) throw new IOException("Merged guide would exceed 4 MiB; existing instructions preserved.");
            if (expected != null && expected.SequenceEqual(payload)) return true;
            string entry = CommandmentsPackageRegistry.GetEntryPath(root) == CommandmentsPackageRegistry.EntryPath ? CommandmentsPackageRegistry.EntryPath : "AI_READ_FIRST.md";
            if (!confirm("Install the portable managed Codex block at:\n" + target + "\n\nRoute: ./GeurtsGameForgeCommandments/" + entry + "\nUser instructions outside the managed block are preserved. An exact old generated guide may be migrated. Moving the complete project preserves this route.\n\nThis separate action can repair root routing; schema-4 documentation Update also installs this portable block.")) return false;
            void Recheck()
            {
                CodexGuideInstaller.ValidateDestination(root, target);
                byte[] currentTarget = ReadTarget(target);
                byte[][] currentGuidance = Snapshot(root);
                if (!Same(expected, currentTarget) || guidance.Length != currentGuidance.Length ||
                    !guidance.Zip(currentGuidance, Same).All(value => value))
                    throw new IOException("Guide or source changed after review. No replacement was performed; review again.");
            }
            Recheck();
            string temporary = Path.Combine(Path.GetDirectoryName(target), ".ggf-root-guide-" + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None)) { stream.Write(payload, 0, payload.Length); stream.Flush(true); }
                Recheck();
                if (expected == null) File.Move(temporary, target); else File.Replace(temporary, target, null);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
            CodexGuideInstaller.ValidateDestination(root, target);
            if (!Same(payload, ReadTarget(target))) throw new IOException("Installed guide verification failed. Inspect the target before retrying.");
            return true;
        }
        /// <summary>Compares exact content and distinguishes a missing guide from an empty file.</summary>
        /// <param name="first">Expected bytes or null for absence.</param>
        /// <param name="second">Observed bytes or null for absence.</param>
        /// <returns>True when both states are identical.</returns>
        private static bool Same(byte[] first, byte[] second) => first == null ? second == null : second != null && first.SequenceEqual(second);
        /// <summary>Reads the validated regular guide within its size limit.</summary>
        /// <param name="path">Resolved guide path.</param>
        /// <returns>The exact bytes or null when the guide is missing.</returns>
        private static byte[] ReadTarget(string path)
        {
            if (!File.Exists(path)) return null;
            if (new FileInfo(path).Length > 4 * 1024 * 1024) throw new IOException("Existing guide exceeds 4 MiB; preserved.");
            return File.ReadAllBytes(path);
        }
        /// <summary>Recognizes both current and historical unmanaged routes with either path separator.</summary>
        /// <param name="text">Decoded instructions outside the portable managed block.</param>
        /// <returns>True if the instructions refer to a supported Commandments entry or historical redirect.</returns>
        internal static bool HasUnmanagedRoute(string text)
        {
            const string folder = CommandmentsIntegration.ManagedContentDirectory;
            int searchFrom = 0;
            while (searchFrom < text.Length)
            {
                int found = text.IndexOf(folder, searchFrom, StringComparison.Ordinal);
                if (found < 0) return false;
                searchFrom = found + 1;
                int separator = found + folder.Length;
                if (separator >= text.Length || (text[separator] != '/' && text[separator] != '\\')) continue;

                // The folder and each entry contain no separators. Match the same ordinal substrings without copying the guide.
                var entry = text.AsSpan(separator + 1);
                if (entry.StartsWith(CommandmentsPackageRegistry.EntryPath.AsSpan()) ||
                    entry.StartsWith(CodexGuideInstaller.EntryPath.AsSpan()) ||
                    entry.StartsWith(CommandmentsPackageRegistry.ManifestPath.AsSpan()))
                    return true;
            }
            return false;
        }

        /// <summary>Compares the known generated guide with normalized existing text.</summary>
        /// <param name="normalized">Existing instructions without a leading BOM or final line breaks.</param>
        /// <param name="payload">Legacy or current exact generated payload.</param>
        /// <returns>True if the complete generated guide matches.</returns>
        private static bool MatchesGeneratedGuide(string normalized, byte[] payload) =>
            normalized == _utf8.GetString(payload).Replace("\r\n", "\n").TrimEnd('\n');

        /// <summary>Captures exact guide authority inputs to refuse stale reviewed writes.</summary>
        /// <param name="root">Explicit project root containing the managed documentation.</param>
        /// <returns>Read-only captured byte arrays for this review.</returns>
        private static byte[][] Snapshot(string root) => CodexGuideInstaller.CaptureGuidance(root);
        /// <summary>Reads a supported exact current template from the selected authority's registered technique.</summary>
        private static string Load(string root, out string templateVersion)
        {
            var registry = CommandmentsPackageRegistry.Read(root);
            string entryPath = registry.EntryRelativePath == CommandmentsPackageRegistry.EntryPath
                ? CommandmentsPackageRegistry.EntryPath : CodexGuideInstaller.EntryPath;
            string entryText = _utf8.GetString(CommandmentsIntegration.ReadLocalBytes(root, entryPath)).TrimStart('\uFEFF');
            if (string.IsNullOrWhiteSpace(entryText)) throw new InvalidDataException("The local documentation entry is empty.");
            string technique = _utf8.GetString(CommandmentsIntegration.ReadLocalBytes(root, CodexGuideInstaller.TechniquePath))
                .TrimStart('\uFEFF').Replace("\r\n", "\n");
            string registeredVersion = registry.GetVersion(CodexGuideInstaller.TechniquePath);
            if ((registeredVersion == "1.4.0" || registeredVersion == "1.5.0") && entryPath != CommandmentsPackageRegistry.EntryPath)
                throw new InvalidDataException("Current portable onboarding requires the complete AGENTS.md authority.");
            templateVersion = registeredVersion == "1.5.0" ? "1.2.0" : registeredVersion == "1.4.0" ? "1.1.0" : "1.0.0";
            var templates = Regex.Matches(technique, @"(?m)^<!-- GEURTS-CODEX-ROOT-TEMPLATE:BEGIN version=""" + Regex.Escape(templateVersion) + @""" -->\n```markdown\n(?<body>[\s\S]*?)^```\n<!-- GEURTS-CODEX-ROOT-TEMPLATE:END -->$");
            if ((registeredVersion != "1.3.0" && registeredVersion != "1.3.1" && registeredVersion != "1.4.0" && registeredVersion != "1.5.0") || !Regex.IsMatch(technique, @"(?m)^\*\*Version:\*\* " + Regex.Escape(registeredVersion) + "$") || templates.Count != 1 || Regex.Matches(technique, "GEURTS-CODEX-ROOT-TEMPLATE:BEGIN").Count != 1 || Regex.Matches(technique, "GEURTS-CODEX-ROOT-TEMPLATE:END").Count != 1)
                throw new InvalidDataException("Portable onboarding requires a supported registered Agent technique and its exact root template. Update the complete Commandments copy manually.");
            string body = templates[0].Groups["body"].Value;
            string entry = templateVersion != "1.0.0" ? CommandmentsPackageRegistry.EntryPath : "AI_READ_FIRST.md";
            if (Regex.Matches(body, Regex.Escape("./GeurtsGameForgeCommandments/" + entry)).Count != 1 || body.Contains("{{")) throw new InvalidDataException("Portable guide route is malformed.");
            return body;
        }
    }
}

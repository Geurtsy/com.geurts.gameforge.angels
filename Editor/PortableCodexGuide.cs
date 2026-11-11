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
        internal static CodexRootGuideStatus Inspect(string root)
        {
            var status = new CodexRootGuideStatus { RoutingState = "unknown", Target = Path.Combine(root, "AGENTS.md"), Detail = "" };
            try
            {
                Load(root); status.DocumentationReady = true;
                string target = CodexGuideInstaller.ValidateDestination(root, status.Target);
                byte[] existing = ReadTarget(target);
                byte[] merged = Render(root, existing);
                status.RoutingState = existing == null ? "missing" : existing.SequenceEqual(merged) ? "ready" : "needs_update";
                status.Detail = status.RoutingState == "ready" ? "Portable root routing verified independently of foundation readiness." : "Explicit installation can add/update the managed block while retaining user instructions.";
            }
            catch (Exception error) { status.RoutingState = status.DocumentationReady ? "conflict" : "unavailable"; status.Detail = error.GetBaseException().Message; }
            return status;
        }
        internal static byte[] Render(string root, byte[] existing)
        {
            string block = Load(root, out string templateVersion);
            string text = existing == null ? "" : _utf8.GetString(existing);
            string newline = text.Contains("\r\n") || !text.Contains("\n") ? "\r\n" : "\n";
            block = ("<!-- GEURTS-CODEX-ROOT:BEGIN version=\"" + templateVersion + "\" -->\n" + block.TrimEnd('\n') + "\n" + End).Replace("\n", newline);
            int starts = Regex.Matches(text, "GEURTS-CODEX-ROOT:BEGIN").Count;
            int ends = Regex.Matches(text, "GEURTS-CODEX-ROOT:END").Count;
            if (starts == 0 && ends == 0)
            {
                // Only an exact known legacy payload is migrated. Other user bytes remain outside our authority.
                string normalized = text.TrimStart('\uFEFF').Replace("\r\n", "\n").TrimEnd('\n');
                if (existing != null && new[] { CodexGuideInstaller.Load(root), CodexGuideInstaller.LoadLegacy(root) }.Any(payload => normalized == _utf8.GetString(payload).Replace("\r\n", "\n").TrimEnd('\n')))
                    text = text.StartsWith("\uFEFF", StringComparison.Ordinal) ? "\uFEFF" : "";
                else if (HasUnmanagedRoute(text))
                    throw new InvalidDataException("An unmanaged Commandments route already exists. Reconcile that route manually before installing the portable block; all existing instructions were preserved.");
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
                if (!Same(expected, ReadTarget(target)) || !guidance.Zip(Snapshot(root), Same).All(value => value)) throw new IOException("Guide or source changed after review. No replacement was performed; review again.");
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
        private static bool Same(byte[] first, byte[] second) => first == null ? second == null : second != null && first.SequenceEqual(second);
        private static byte[] ReadTarget(string path)
        {
            if (!File.Exists(path)) return null;
            if (new FileInfo(path).Length > 4 * 1024 * 1024) throw new IOException("Existing guide exceeds 4 MiB; preserved.");
            return File.ReadAllBytes(path);
        }
        /// <summary>Recognizes both current and historical unmanaged routes without modifying user instructions.</summary>
        private static bool HasUnmanagedRoute(string text) => new[] { "AGENTS.md", "AI_READ_FIRST.md", "GeurtsTechniqueManifest.md" }
            .Any(entry => text.Replace('\\', '/').Contains("GeurtsGameForgeCommandments/" + entry));
        private static byte[][] Snapshot(string root) => CodexGuideInstaller.CaptureGuidance(root);
        private static string Load(string root) => Load(root, out _);
        /// <summary>Reads a supported exact current template from the selected authority's registered technique.</summary>
        private static string Load(string root, out string templateVersion)
        {
            var sources = Snapshot(root).Select(bytes => _utf8.GetString(bytes).TrimStart('\uFEFF').Replace("\r\n", "\n")).ToArray();
            if (string.IsNullOrWhiteSpace(sources[1])) throw new InvalidDataException("The local documentation entry is empty.");
            string technique = sources[0];
            string registeredVersion = CommandmentsPackageRegistry.Read(root).GetVersion("GeurtsTechniques/GeurtsAgentTechnique.md");
            if ((registeredVersion == "1.4.0" || registeredVersion == "1.5.0") && CommandmentsPackageRegistry.GetEntryPath(root) != CommandmentsPackageRegistry.EntryPath)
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

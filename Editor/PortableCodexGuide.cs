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
    internal static class PortableCodexGuide
    {
        private const string Begin = "<!-- GEURTS-CODEX-ROOT:BEGIN version=\"1.0.0\" -->";
        private const string End = "<!-- GEURTS-CODEX-ROOT:END -->";
        private static readonly UTF8Encoding _utf8 = new UTF8Encoding(false, true);
        private static readonly string[] _sources = { "AI_READ_FIRST.md", "GeurtsTechniqueManifest.md", "GeurtsTechniques/GeurtsAgentTechnique.md" };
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
            string block = Load(root);
            string text = existing == null ? "" : _utf8.GetString(existing);
            string newline = text.Contains("\r\n") || !text.Contains("\n") ? "\r\n" : "\n";
            block = (Begin + "\n" + block.TrimEnd('\n') + "\n" + End).Replace("\n", newline);
            int starts = Regex.Matches(text, "GEURTS-CODEX-ROOT:BEGIN").Count;
            int ends = Regex.Matches(text, "GEURTS-CODEX-ROOT:END").Count;
            if (starts == 0 && ends == 0)
            {
                // Only an exact known legacy payload is migrated. Other user bytes remain outside our authority.
                byte[] legacy = CodexGuideInstaller.Load(root);
                if (existing != null && text.TrimStart('\uFEFF').Replace("\r\n", "\n").TrimEnd('\n') == _utf8.GetString(legacy).Replace("\r\n", "\n").TrimEnd('\n'))
                    text = text.StartsWith("\uFEFF", StringComparison.Ordinal) ? "\uFEFF" : "";
                else if (text.Contains("GeurtsGameForgeCommandments/AI_READ_FIRST.md") || text.Contains("GeurtsGameForgeCommandments\\AI_READ_FIRST.md"))
                    throw new InvalidDataException("An unmanaged Commandments route already exists. Reconcile that route manually before installing the portable block; all existing instructions were preserved.");
                return _utf8.GetBytes(text + (text.Length == 0 || text == "\uFEFF" ? "" : text.EndsWith(newline, StringComparison.Ordinal) ? newline : newline + newline) + block + newline);
            }
            if (starts != 1 || ends != 1) throw new InvalidDataException("Duplicate or incomplete portable guide markers; existing guide preserved.");
            var match = Regex.Match(text, @"(?m)^" + Regex.Escape(Begin) + @"\r?\n[\s\S]*?^" + Regex.Escape(End) + @"(?=\r?$)");
            if (!match.Success) throw new InvalidDataException("Unsupported or malformed portable guide block; existing guide preserved.");
            string outside = text.Substring(0, match.Index) + text.Substring(match.Index + match.Length);
            if (outside.Contains("GeurtsGameForgeCommandments/AI_READ_FIRST.md") || outside.Contains("GeurtsGameForgeCommandments\\AI_READ_FIRST.md"))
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
            if (!confirm("Install the portable managed Codex block at:\n" + target + "\n\nRoute: ./GeurtsGameForgeCommandments/AI_READ_FIRST.md\nUser instructions outside the managed block are preserved. An exact old generated guide may be migrated. Moving the complete project preserves this route.\n\nThis is a separate explicit action; documentation Update never installs it.")) return false;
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
        private static byte[][] Snapshot(string root) => _sources.Concat(CommandmentsPackageRegistry.Read(root).SourcePaths)
            .Distinct(StringComparer.Ordinal).Select(source => CommandmentsIntegration.ReadLocalBytes(root, source)).ToArray();
        private static string Load(string root)
        {
            var sources = Snapshot(root).Select(bytes => _utf8.GetString(bytes).TrimStart('\uFEFF').Replace("\r\n", "\n")).ToArray();
            if (string.IsNullOrWhiteSpace(sources[0])) throw new InvalidDataException("The local documentation entry is empty.");
            string technique = sources[2];
            string registeredVersion = CommandmentsPackageRegistry.Read(root).GetVersion("GeurtsTechniques/GeurtsAgentTechnique.md");
            var templates = Regex.Matches(technique, @"(?m)^<!-- GEURTS-CODEX-ROOT-TEMPLATE:BEGIN version=""1\.0\.0"" -->\n```markdown\n(?<body>[\s\S]*?)^```\n<!-- GEURTS-CODEX-ROOT-TEMPLATE:END -->$");
            if (registeredVersion != "1.3.0" || !Regex.IsMatch(technique, @"(?m)^\*\*Version:\*\* 1\.3\.0$") || templates.Count != 1 || Regex.Matches(technique, "GEURTS-CODEX-ROOT-TEMPLATE:BEGIN").Count != 1 || Regex.Matches(technique, "GEURTS-CODEX-ROOT-TEMPLATE:END").Count != 1)
                throw new InvalidDataException("Portable onboarding requires manifest-registered Agent technique 1.3.0 and root template 1.0.0. Update the complete Commandments copy manually.");
            string body = templates[0].Groups["body"].Value;
            if (Regex.Matches(body, Regex.Escape("./GeurtsGameForgeCommandments/AI_READ_FIRST.md")).Count != 1 || body.Contains("{{")) throw new InvalidDataException("Portable guide route is malformed.");
            return body;
        }
    }
}

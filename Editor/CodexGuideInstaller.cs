// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.

using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

using Geurts.GameForge.God.Editor;

namespace Geurts.GameForge.Angels.Editor
{
    /// <summary>Installs the explicitly selected, versioned Codex guide through the owner's existing overwrite confirmation.</summary>
    internal static class CodexGuideInstaller
    {
        internal const string ActionLabel = "Install Codex guide";
        internal const string TechniquePath = "GeurtsTechniques/GeurtsAgentTechnique.md";
        internal const string EntryPath = "AI_READ_FIRST.md";
        internal const string EntryPlaceholder = "{{GEURTS_DOCUMENTATION_ENTRY_POINT}}";
        private static readonly UTF8Encoding _utf8 = new UTF8Encoding(false, true);

        /// <summary>Prompts for one existing destination folder and starts an explicit selected-guide review.</summary>
        internal static void ChooseAndInstall()
        {
            if (!CanInstall()) return;
            string projectRoot = AngelsOperations.ProjectRoot;
            string folder = EditorUtility.OpenFolderPanel("Choose where to install AGENTS.md", projectRoot, "");
            if (string.IsNullOrEmpty(folder)) return;
            string target = Path.Combine(folder, "AGENTS.md");
            try
            {
                if (!Install(projectRoot, target, CodexGuideConfirmation.Confirm)) return;
                string message = "Installed the Codex guide at:\n" + target + "\n\nDocumentation entry point:\n" +
                                 GetEntryPoint(projectRoot) + "\n\n" + DiscoveryNotice();
                EditorUtility.DisplayDialog("Codex Guide Installed", message, "Close");
            }
            catch (Exception exception)
            {
                EditorUtility.DisplayDialog("Codex Guide Installation Failed", exception.Message, "Close");
            }
        }

        /// <summary>Reads the Angels operation guard before starting the native folder picker.</summary>
        /// <returns>True when the installed owner is ready for a review.</returns>
        private static bool CanInstall()
        {
            return AngelsOperations.UnavailableReason == null;
        }

        /// <summary>Replaces the explicitly selected guide after its source and target survive cancel-default review.</summary>
        /// <param name="projectRoot">Project supplying the registered documentation.</param>
        /// <param name="target">Selected existing folder’s AGENTS.md path.</param>
        /// <param name="confirm">Callback for reviewing the target, source entry and overwrite effect.</param>
        /// <returns>True for a verified write, or false when selection or review is cancelled.</returns>
        internal static bool Install(string projectRoot, string target, Func<string, bool> confirm)
        {
            if (string.IsNullOrWhiteSpace(target)) return false;
            target = ValidateDestination(projectRoot, target);
            string fullRoot = Path.GetFullPath(projectRoot);
            // Prepare from the installed, manifest-selected technique before asking to overwrite anything.
            byte[][] guidance = CaptureGuidance(fullRoot);
            byte[] payload = Load(fullRoot);
            byte[] expected = File.Exists(target) ? ReadBounded(target) : null;
            string message = "Create the Codex guide at:\n" + target + "\n\nIt will direct the AI to:\n" +
                             GetEntryPoint(fullRoot) + "\n\n" + DiscoveryNotice() +
                             (IsWithin(target, fullRoot) ? "" : "\n\nThis destination is outside the Unity project. Its guide applies through that folder's Codex discovery scope.") +
                             "\n\nWARNING: If this guide already exists, installation will overwrite all of its contents. " +
                             "Local changes will be lost. No backup is created.";
            if (!confirm(message)) return false;
            ValidateDestination(fullRoot, target);
            byte[][] currentGuidance = CaptureGuidance(fullRoot);
            if (guidance.Length != currentGuidance.Length || !guidance.Zip(currentGuidance, (before, after) => before.SequenceEqual(after)).All(equal => equal) ||
                !Load(fullRoot).SequenceEqual(payload) || (expected == null ? File.Exists(target) : !File.Exists(target) || !ReadBounded(target).SequenceEqual(expected)))
                throw new IOException("Guide or guidance bytes changed after review. Review the selected destination again.");
            // Atomic directory-entry replacement preserves other hard-link aliases without a backup.
            string temporary = Path.Combine(Path.GetDirectoryName(target), ".ggf-guide-" + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None)) { stream.Write(payload, 0, payload.Length); stream.Flush(true); }
                ValidateDestination(fullRoot, target);
                if (expected == null ? File.Exists(target) : !File.Exists(target) || !ReadBounded(target).SequenceEqual(expected)) throw new IOException("The selected guide changed before replacement. Review again.");
                if (expected == null) File.Move(temporary, target); else File.Replace(temporary, target, null);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
            if (!File.ReadAllBytes(target).SequenceEqual(payload))
                throw new IOException("The installed guide could not be verified. Run Install Codex guide again.");
            return true;
        }

        /// <summary>Reads the chosen guide's exact bytes after checking the supported size.</summary>
        /// <param name="path">Validated guide path.</param>
        /// <returns>The original file bytes.</returns>
        private static byte[] ReadBounded(string path)
        {
            if (new FileInfo(path).Length > 4 * 1024 * 1024) throw new IOException("The selected guide exceeds 4 MiB.");
            return File.ReadAllBytes(path);
        }
        /// <summary>Resolves a permitted existing destination folder and exact, unlinked AGENTS.md filename.</summary>
        /// <param name="projectRoot">Project whose managed and game-design directories are protected.</param>
        /// <param name="target">Explicit candidate guide path.</param>
        /// <returns>The validated absolute path.</returns>
        internal static string ValidateDestination(string projectRoot, string target)
        {
            target = Path.GetFullPath(target);
            string name = Path.GetFileName(target);
            if (name != "AGENTS.md")
                throw new InvalidDataException("The Codex guide must be named AGENTS.md.");
            string folder = Path.GetDirectoryName(target);
            string fullRoot = Path.GetFullPath(projectRoot);
            string documentation = Path.Combine(fullRoot, CommandmentsIntegration.ManagedContentDirectory);
            if (IsWithin(target, documentation) || IsWithin(target, Path.Combine(fullRoot, "GeurtsGameForgeDocumentation")) || IsWithin(target, Path.Combine(fullRoot, "Docs", "GameDesign")))
                throw new InvalidDataException("Choose a location outside the managed documentation and Docs/GameDesign folders.");
            if (!Directory.Exists(folder)) throw new DirectoryNotFoundException("Choose an existing destination folder.");
            ValidateTarget(target);
            return target;
        }

        /// <summary>Resolves the installed guide entry as a forward-slash absolute path.</summary>
        /// <param name="projectRoot">Project supplying the installed documentation.</param>
        /// <returns>The path inserted into the generated guide.</returns>
        internal static string GetEntryPoint(string projectRoot)
        {
            return Path.GetFullPath(Path.Combine(projectRoot,
                CommandmentsIntegration.ManagedContentDirectory, GuideEntryPath(projectRoot))).Replace('\\', '/');
        }

        /// <summary>Retains the actual historical guide target while current guides use the single authority directly.</summary>
        private static string GuideEntryPath(string projectRoot) => CommandmentsPackageRegistry.GetEntryPath(projectRoot) == CommandmentsPackageRegistry.EntryPath ? CommandmentsPackageRegistry.EntryPath : EntryPath;

        /// <summary>Captures exact related technique, guide entry and registry bytes for post-review drift refusal.</summary>
        internal static byte[][] CaptureGuidance(string projectRoot) => new[] { TechniquePath, GuideEntryPath(projectRoot) }
            .Concat(CommandmentsPackageRegistry.Read(projectRoot).SourcePaths).Distinct(StringComparer.Ordinal)
            .Select(path => CommandmentsIntegration.ReadLocalBytes(projectRoot, path)).ToArray();

        /// <summary>Validates the current registered technique and renders its supported selected-folder guide.</summary>
        /// <param name="projectRoot">Project supplying the local technique, registry and entry point.</param>
        /// <returns>The exact generated UTF-8 bytes.</returns>
        internal static byte[] Load(string projectRoot)
        {
            string entry = Read(projectRoot, GuideEntryPath(projectRoot));
            string technique = Read(projectRoot, TechniquePath);
            if (string.IsNullOrWhiteSpace(entry)) throw new InvalidDataException("The documentation entry point is empty.");
            string registeredVersion = CommandmentsPackageRegistry.Read(projectRoot).GetVersion(TechniquePath);
            if ((registeredVersion == "1.4.0" || registeredVersion == "1.5.0") && CommandmentsPackageRegistry.GetEntryPath(projectRoot) != CommandmentsPackageRegistry.EntryPath)
                throw new InvalidDataException("The current guide requires the complete AGENTS.md documentation authority.");
            string templateVersion = (registeredVersion == "1.4.0" || registeredVersion == "1.5.0") ? "1.2.0" : "1.1.0";
            MatchCollection templates = Regex.Matches(technique,
                @"(?m)^<!-- GEURTS-CODEX-GUIDE-BEGIN version=""" + Regex.Escape(templateVersion) + @""" -->\n```markdown\n(?<body>[\s\S]*?)^```\n<!-- GEURTS-CODEX-GUIDE-END -->$");
            Match techniqueVersion = Regex.Match(technique, @"(?m)^\*\*Version:\*\* (?<version>(?:1\.1\.[01]|1\.2\.0|1\.3\.[01]|1\.[45]\.0))$");
            if (templates.Count != 1 ||
                Regex.Matches(technique, "GEURTS-CODEX-GUIDE-BEGIN").Count != 1 ||
                Regex.Matches(technique, "GEURTS-CODEX-GUIDE-END").Count != 1 ||
                !techniqueVersion.Success || registeredVersion != techniqueVersion.Groups["version"].Value)
                throw new InvalidDataException("The installed documentation must contain a supported registered Codex guide technique through v1.5.0 and its exact supported template. Update documentation and try again.");
            string body = templates[0].Groups["body"].Value;
            if (Regex.Matches(body, Regex.Escape(EntryPlaceholder)).Count != 1)
                throw new InvalidDataException("The Codex guide template must contain exactly one documentation entry point placeholder.");
            string entryPoint = GetEntryPoint(projectRoot);
            if (entryPoint.IndexOfAny(new[] { '\r', '\n', '`' }) >= 0)
                throw new InvalidDataException("The project path cannot be represented safely in the guide.");
            return _utf8.GetBytes(body.Replace(EntryPlaceholder, entryPoint));
        }

        /// <summary>Renders the exact historical selected-folder payload solely for safe legacy recognition.</summary>
        internal static byte[] LoadLegacy(string projectRoot)
        {
            string version = CommandmentsPackageRegistry.Read(projectRoot).GetVersion(TechniquePath);
            if (version != "1.4.0" && version != "1.5.0") return Load(projectRoot);
            string technique = Read(projectRoot, TechniquePath);
            var matches = Regex.Matches(technique, @"(?m)^<!-- GEURTS-CODEX-LEGACY-GUIDE-BEGIN version=""1\.1\.0"" -->\n```markdown\n(?<body>[\s\S]*?)^```\n<!-- GEURTS-CODEX-LEGACY-GUIDE-END -->$");
            if (matches.Count != 1) throw new InvalidDataException("Historical guide recognition payload is missing or ambiguous.");
            string body = matches[0].Groups["body"].Value;
            if (Regex.Matches(body, Regex.Escape(EntryPlaceholder)).Count != 1) throw new InvalidDataException("Historical guide placeholder is malformed.");
            string entryPoint = Path.GetFullPath(Path.Combine(projectRoot, CommandmentsIntegration.ManagedContentDirectory, EntryPath)).Replace('\\', '/');
            return _utf8.GetBytes(body.Replace(EntryPlaceholder, entryPoint));
        }

        /// <summary>Reads one contained local documentation file as strict UTF-8 and normalizes it for template parsing.</summary>
        /// <param name="projectRoot">Project supplying the managed documentation.</param>
        /// <param name="relativePath">Validated path within that managed documentation copy.</param>
        /// <returns>The decoded text with LF newlines.</returns>
        private static string Read(string projectRoot, string relativePath)
        {
            string relative = CommandmentsIntegration.ManagedContentDirectory + "/" + relativePath;
            ForgeProjectPaths.RequireRegularTarget(projectRoot, relative, false);
            string path = ForgeProjectPaths.SafePath(projectRoot, relative);
            if (!File.Exists(path)) throw new FileNotFoundException("Update Geurts Game Forge Commandments first. Missing " + relative);
            return _utf8.GetString(CommandmentsIntegration.ReadLocalBytes(projectRoot, relativePath)).TrimStart('\uFEFF').Replace("\r\n", "\n").Replace('\r', '\n');
        }

        /// <summary>Checks whether an absolute path lies beneath the specified directory.</summary>
        /// <param name="path">Absolute target under review.</param>
        /// <param name="root">Absolute parent directory.</param>
        /// <returns>True for descendants of the directory.</returns>
        private static bool IsWithin(string path, string root)
        {
            return path.StartsWith(root.TrimEnd('\\', '/') + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Rejects an occupying directory, linked path or invalid ancestor before guide file access.</summary>
        /// <param name="target">Resolved absolute guide path.</param>
        private static void ValidateTarget(string target)
        {
            ForgeProjectPaths.RequireRegularTarget(Path.GetPathRoot(target),
                target.Substring(Path.GetPathRoot(target).Length).Replace('\\', '/'), false);
        }

        /// <summary>Explains which new Codex tasks can discover the selected guide.</summary>
        /// <returns>Folder-relative discovery guidance.</returns>
        private static string DiscoveryNotice()
        {
            return "Start a new Codex task in this folder or a descendant within the same project to load the guide automatically.";
        }
    }
}

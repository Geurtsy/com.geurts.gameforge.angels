// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

using Geurts.GameForge.God.Editor;

namespace Geurts.GameForge.Angels.Editor
{
    /// <summary>Imports a user-selected Markdown document and owns only its primary and imported-document routing sections in the project manifest.</summary>
    internal static class BuildForgeGameDesign
    {
        internal const string ManifestPath = "Docs/GameDesign/GameDesignManifest.md";
        private const string DesignFolder = "Docs/GameDesign";
        private const int MaximumImportDocumentBytes = 4 * 1024 * 1024;
        private const int ComparisonBufferBytes = 8192;
        private const string TemplatePath = "GeurtsGameForgeCommandments/Tools/AIAgentInstructionTemplates/GameDesign/GameDesignManifest.md";
        private const string PrimaryBegin = "<!-- GEURTS-GDD-PRIMARY-BEGIN version=\"1.0.0\" -->";
        private const string PrimaryEnd = "<!-- GEURTS-GDD-PRIMARY-END -->";
        private const string IndexBegin = "<!-- GEURTS-GDD-MANIFEST-BEGIN version=\"0.7.0\" -->";
        private const string IndexEnd = "<!-- GEURTS-GDD-MANIFEST-END -->";
        private const string PrimaryLabel = "**Primary document:** `";

        private const string ImportsBegin = "<!-- GEURTS-GDD-IMPORTS-BEGIN version=\"1.0.0\" -->";
        private const string ImportsEnd = "<!-- GEURTS-GDD-IMPORTS-END -->";

        // Retain the explicit single-primary operation for existing callers.
        /// <summary>Imports one explicitly selected Markdown file and makes it the primary route.</summary>
        /// <param name="root">The selected Unity project root.</param>
        /// <param name="sourcePath">The absolute Markdown file path.</param>
        /// <returns>The resulting project-relative primary document path.</returns>
        internal static string Import(string root, string sourcePath) => ImportBatch(root, new[] { sourcePath }, sourcePath, false)[0];

        /// <summary>Imports an explicitly selected batch, preserving the primary unless a selected source is supplied. Returns null when replacement is cancelled.</summary>
        internal static string[] ImportDocuments(string root, string[] sources, string primarySource = null, Func<string[], bool> confirmOverwrite = null) =>
            ImportBatch(root, sources, primarySource, true, confirmOverwrite);

        /// <summary>Retains the source bytes and expected destination content for one reviewed import.</summary>
        private sealed class PendingDocument
        {
            internal string Source;
            internal string Relative;
            internal byte[] Bytes;
            internal byte[] Expected;
            internal bool NeedsWrite => Expected == null || !Expected.SequenceEqual(Bytes);
        }

        /// <summary>Reads a selected document or manifest within the import size bound.</summary>
        /// <param name="path">The validated absolute file path.</param>
        /// <returns>A fresh snapshot of the file bytes.</returns>
        private static byte[] ReadBounded(string path) => ReadBounded(path, MaximumImportDocumentBytes);

        /// <summary>Caps the snapshot on the opened file before allocating or reading its contents.</summary>
        /// <param name="path">The validated absolute file path.</param>
        /// <param name="maximumBytes">The byte limit for the consuming operation.</param>
        /// <param name="overLimit">The context-specific error for an oversized file, when required.</param>
        /// <returns>The exact file bytes in their original order.</returns>
        private static byte[] ReadBounded(string path, int maximumBytes, string overLimit = null)
        {
            using var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            long length = input.Length;
            if (length > maximumBytes)
            {
                if (overLimit != null) throw new InvalidOperationException(overLimit);
                throw new IOException("A selected GDD or manifest exceeds 4 MiB: " + path);
            }

            var bytes = new byte[(int)length];
            int offset = 0;
            while (offset < bytes.Length)
            {
                int count = input.Read(bytes, offset, bytes.Length - offset);
                if (count == 0) throw new EndOfStreamException("The Game Design file became shorter during the read: " + path);
                offset += count;
            }
            if (input.ReadByte() != -1) throw new IOException("The Game Design file grew during the read: " + path);
            return bytes;
        }
        /// <summary>Preflights selected files and their exact routes before committing verified imports.</summary>
        /// <param name="root">The selected Unity project root.</param>
        /// <param name="sources">The explicit absolute Markdown source paths.</param>
        /// <param name="primarySource">The source selected as primary, when provided.</param>
        /// <param name="registerImports">Whether to include the imported-document list.</param>
        /// <param name="confirmOverwrite">The optional callback authorizing displayed replacements.</param>
        /// <returns>The admitted relative document paths, or null on cancellation.</returns>
        private static string[] ImportBatch(string root, string[] sources, string primarySource, bool registerImports, Func<string[], bool> confirmOverwrite = null)
        {
            root = ValidateRoot(root);
            if (sources == null || sources.Length == 0 || sources.Length > 32) throw new InvalidOperationException("Select one to 32 Markdown documents.");
            var pending = new List<PendingDocument>();
            string designRoot = ForgeProjectLayout.SafePath(root, DesignFolder);
            foreach (string selected in sources)
            {
                string source = ValidateSourcePath(selected);
                string relative = DesignFolder + "/" + (IsWithin(source, designRoot)
                    ? source.Substring(designRoot.Length + 1).Replace('\\', '/') : Path.GetFileName(source));
                string destination = ValidateDocumentPath(root, relative);
                byte[] bytes = ReadBounded(source);
                ReadText(bytes, "The selected Game Design Document");
                if (Directory.Exists(destination)) throw new InvalidOperationException("A folder blocks the imported document: " + relative);
                byte[] expected = File.Exists(destination) ? ReadBounded(destination) : null;
                if (expected != null && !expected.SequenceEqual(bytes) && (File.GetAttributes(destination) & FileAttributes.ReadOnly) != 0)
                    throw new InvalidOperationException("The existing document is read-only. Make it writable before importing: " + relative);
                if (pending.Any(item => string.Equals(item.Relative, relative, StringComparison.OrdinalIgnoreCase) && !item.Bytes.SequenceEqual(bytes)))
                    throw new InvalidOperationException("Selected documents have the same destination: " + relative + ". Rename one before importing.");
                pending.Add(new PendingDocument { Source = source, Relative = relative, Bytes = bytes, Expected = expected });
            }
            string manifestPath = ForgeProjectLayout.SafePath(root, ManifestPath);
            if (Directory.Exists(manifestPath)) throw new InvalidOperationException("A folder blocks " + ManifestPath + ".");
            byte[] expectedManifest = File.Exists(manifestPath) ? ReadBounded(manifestPath) : null;
            byte[] manifestBytes = expectedManifest;
            if (manifestBytes == null)
            {
                string template = ForgeProjectLayout.SafePath(root, TemplatePath);
                if (!File.Exists(template)) throw new InvalidOperationException("The installed Game Design manifest template is missing. Update the Documentation companion first: " + TemplatePath);
                manifestBytes = Geurts.GameForge.God.Editor.CommandmentsIntegration.ReadLocalBytes(root, "Tools/AIAgentInstructionTemplates/GameDesign/GameDesignManifest.md");
            }
            var manifest = ReadText(manifestBytes, "The Game Design manifest");
            var section = ReadSection(root, manifest.Text, false);
            var imports = ReadImports(manifest.Text);
            string primary = section.Path;
            if (primarySource != null)
            {
                string source = ValidateSourcePath(primarySource);
                primary = pending.FirstOrDefault(item => string.Equals(item.Source, source, StringComparison.OrdinalIgnoreCase))?.Relative;
                if (primary == null) throw new InvalidOperationException("Choose the primary from the selected documents.");
            }
            if (primary == null) throw new InvalidOperationException("Choose one selected document as the primary game context before importing.");
            string newline = FindNewline(section.Length > 0 ? manifest.Text.Substring(section.Start, section.Length) : manifest.Text);
            var replacements = new List<(Section section, string text)>();
            string primaryBlock = RenderPrimary(primary, newline, Geurts.GameForge.God.Editor.CommandmentsPackageRegistry.GetEntryPath(root) == "AGENTS.md");
            if (section.Length > 0) replacements.Add((section, primaryBlock));
            string appended = section.Length == 0 ? primaryBlock : "";
            if (registerImports)
            {
                var paths = imports.Paths.Concat(pending.Select(item => item.Relative)).Concat(new[] { primary, section.Path })
                    .Where(path => path != null).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(path => path, StringComparer.Ordinal).ToArray();
                string block = RenderImports(paths, imports.Length > 0 ? FindNewline(manifest.Text.Substring(imports.Start, imports.Length)) : newline);
                if (imports.Length > 0) replacements.Add((imports, block));
                else appended += (appended.Length > 0 ? newline + newline : "") + block;
            }
            if (appended.Length > 0)
            {
                if (IsInsideFence(manifest.Text, manifest.Text.Length)) throw new InvalidOperationException("Close the manifest's Markdown code fence before importing.");
                appended = (manifest.Text.EndsWith("\n", StringComparison.Ordinal) || manifest.Text.EndsWith("\r", StringComparison.Ordinal) ? newline : newline + newline) + appended + newline;
                replacements.Add((new Section { Start = manifest.Text.Length }, appended));
            }
            // Descending edits retain the original offsets and exact bytes outside owned sections.
            byte[] updatedManifest = manifestBytes;
            foreach (var replacement in replacements.OrderByDescending(item => item.section.Start))
                updatedManifest = ReadText(updatedManifest, "The Game Design manifest").Replace(replacement.section.Start, replacement.section.Length, replacement.text);
            bool changeManifest = expectedManifest == null || !updatedManifest.SequenceEqual(expectedManifest);
            if (changeManifest && expectedManifest != null && (File.GetAttributes(manifestPath) & FileAttributes.ReadOnly) != 0)
                throw new InvalidOperationException("The Game Design manifest is read-only. Make it writable before importing: " + ManifestPath);

            string[] overwritePaths = pending.Where(item => item.Expected != null && item.NeedsWrite).Select(item => item.Relative)
                .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(path => path, StringComparer.Ordinal).ToArray();
            if (overwritePaths.Length > 0)
            {
                if (confirmOverwrite == null)
                    throw new InvalidOperationException("Existing documents differ: " + string.Join(", ", overwritePaths) + ". Rename the selected files or explicitly confirm replacement in Build Forge.");
                // The complete batch and manifest are valid before asking. Cancellation performs no writes.
                if (!confirmOverwrite(overwritePaths)) return null;
            }

            var changed = new List<string>();
            try
            {
                // The warning yields control to the user: reject all drift before beginning this batch.
                foreach (var item in pending)
                {
                    ValidateSourcePath(item.Source);
                    if (!ReadBounded(item.Source).SequenceEqual(item.Bytes)) throw new InvalidOperationException("A selected document changed during import. Try importing it again.");
                    ValidateDocumentPath(root, item.Relative);
                    RequireExpectedFile(root, item.Relative, item.Expected);
                    if (item.Expected != null && item.NeedsWrite && (File.GetAttributes(ForgeProjectLayout.SafePath(root, item.Relative)) & FileAttributes.ReadOnly) != 0)
                        throw new InvalidOperationException("The existing document became read-only: " + item.Relative);
                }
                RequireExpectedFile(root, ManifestPath, expectedManifest);
                if (changeManifest && expectedManifest != null && (File.GetAttributes(ForgeProjectLayout.SafePath(root, ManifestPath)) & FileAttributes.ReadOnly) != 0)
                    throw new InvalidOperationException("The Game Design manifest became read-only. Make it writable before importing.");
                EnsureDirectory(root, "Docs");
                EnsureDirectory(root, DesignFolder);
                foreach (var item in pending.GroupBy(item => item.Relative, StringComparer.OrdinalIgnoreCase).Select(group => group.First()))
                {
                    ValidateSourcePath(item.Source);
                    if (!ReadBounded(item.Source).SequenceEqual(item.Bytes)) throw new InvalidOperationException("A selected document changed during import. Try importing it again.");
                    ValidateDocumentPath(root, item.Relative);
                    if (item.NeedsWrite)
                    {
                        AtomicWrite(root, item.Relative, item.Bytes, item.Expected);
                        changed.Add(item.Relative + (item.Expected == null ? " (copied)" : " (overwritten)"));
                    }
                }
                foreach (var item in pending)
                    if (!ReadBounded(ValidateDocumentPath(root, item.Relative)).SequenceEqual(item.Bytes))
                        throw new InvalidOperationException("An imported document changed before registration. Try importing it again.");
                if (changeManifest) AtomicWrite(root, ManifestPath, updatedManifest, expectedManifest);
                if (!ReadBounded(ForgeProjectLayout.SafePath(root, ManifestPath)).SequenceEqual(updatedManifest))
                    throw new InvalidOperationException("The Game Design manifest changed before import completed. Recheck its routing before trying again.");
                return pending.Select(item => item.Relative).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            }
            catch (Exception exception)
            {
                throw new InvalidOperationException("Game Design import failed. " + (changed.Count > 0
                    ? "These changes remain without rollback; registration did not complete: " + string.Join(", ", changed) + ". " : "No documents were changed. Any newly created folders remain. ") + exception.Message, exception);
            }
        }

        /// <summary>Rejects a changed or newly occupied destination after import review.</summary>
        /// <param name="root">The selected Unity project root.</param>
        /// <param name="relative">The reviewed project-relative target.</param>
        /// <param name="expected">The expected existing bytes, or null for a new file.</param>
        private static void RequireExpectedFile(string root, string relative, byte[] expected)
        {
            CheckAbsolutePath(root);
            string path = ForgeProjectLayout.SafePath(root, relative);
            bool matches = !Directory.Exists(path) && (expected == null ? !File.Exists(path) : File.Exists(path) && ReadBounded(path).SequenceEqual(expected));
            if (!matches) throw new InvalidOperationException("The file changed while import was being confirmed: " + relative + ". Its current content was preserved. Review the files and try again.");
        }

        /// <summary>Reads only registered paths, including legacy primary-only manifests. Does not enumerate design files.</summary>
        internal static string[] GetDocumentPaths(string root)
        {
            root = ValidateRoot(root);
            string path = ForgeProjectLayout.SafePath(root, ManifestPath);
            if (!File.Exists(path)) return Array.Empty<string>();
            string text = ReadText(ReadBounded(path), "The Game Design manifest").Text;
            string primary = ReadSection(root, text, false).Path;
            return ReadImports(text).Paths.Concat(new[] { primary }).Where(item => item != null)
                .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(item => item, StringComparer.Ordinal).ToArray();
        }

        /// <summary>Revalidates one registered document before opening it or selecting it as primary.</summary>
        internal static string ResolveDocument(string root, string relative)
        {
            root = ValidateRoot(root);
            if (!GetDocumentPaths(root).Contains(relative, StringComparer.OrdinalIgnoreCase))
                throw new InvalidOperationException("This document is no longer registered. Recheck the document list.");
            string path = ValidateDocumentPath(root, relative);
            if (!File.Exists(path)) throw new InvalidOperationException("Missing document: " + relative + ". Restore it or import the original file again.");
            ReadText(ReadBounded(path), "The Game Design Document");
            return path;
        }

        /// <summary>Reads the supported imported-document section and rejects ambiguous or modified routing.</summary>
        /// <param name="text">The full decoded manifest.</param>
        /// <returns>The section bounds and admitted registered paths.</returns>
        private static Section ReadImports(string text)
        {
            var imports = FindBlock(text, "GEURTS-GDD-IMPORTS", ImportsBegin, ImportsEnd);
            if (imports.Length == 0) return imports;
            foreach (var other in new[] { FindBlock(text, "GEURTS-GDD-MANIFEST", IndexBegin, IndexEnd), FindBlock(text, "GEURTS-GDD-PRIMARY", PrimaryBegin, PrimaryEnd) })
                if (other.Length > 0 && imports.Start < other.Start + other.Length && imports.Start + imports.Length > other.Start)
                    throw new InvalidOperationException("Imported documents must be outside the primary section and managed index.");
            string block = NormalizeNewlines(text.Substring(imports.Start, imports.Length));
            imports.Paths = Regex.Matches(block, @"(?m)^- `([^`\r\n]+)`$").Cast<Match>().Select(match => match.Groups[1].Value).ToArray();
            foreach (string path in imports.Paths) ValidateDocumentReference(path);
            if (imports.Paths.Length == 0 || imports.Paths.Distinct(StringComparer.OrdinalIgnoreCase).Count() != imports.Paths.Length || block != RenderImports(imports.Paths, "\n"))
                throw new InvalidOperationException("The imported-document section is modified or ambiguous. Preserve manual notes outside its markers and resolve the section before importing.");
            return imports;
        }

        /// <summary>Renders the managed imported-document list without assigning design authority.</summary>
        /// <param name="paths">The ordered registered project-relative paths.</param>
        /// <param name="newline">The selected document newline sequence.</param>
        /// <returns>The complete managed block.</returns>
        private static string RenderImports(string[] paths, string newline) => string.Join(newline, new[]
        {
            ImportsBegin, "## Imported Game Design Documents", "",
            "These selected documents supplement the primary game context. Import does not assign design authority or classification.", "",
            string.Join(newline, paths.Select(path => "- `" + path + "`")), ImportsEnd
        });

        /// <summary>Checks only the exact manifest and selected document; it never scans or changes project content.</summary>
        internal static bool TryGetPrimary(string root, out string relativePath, out string detail)
        {
            relativePath = null;
            try
            {
                root = ValidateRoot(root);
                string manifestPath = ForgeProjectLayout.SafePath(root, ManifestPath);
                if (Directory.Exists(manifestPath)) throw new InvalidOperationException("A folder blocks " + ManifestPath + ".");
                if (!File.Exists(manifestPath))
                {
                    detail = "No primary Game Design Document is configured. Import a Markdown (.md) document.";
                    return false;
                }
                // Expose only a structurally valid, safe relative reference before checking file state.
                // Status observers must keep watching a hidden, linked or missing source for later repair.
                string manifestText = ReadText(ReadBounded(manifestPath), "The Game Design manifest").Text;
                var section = ReadSection(root, manifestText, false);
                relativePath = section.Path;
                ReadImports(manifestText);
                if (relativePath == null)
                {
                    detail = "No primary Game Design Document is configured. Import a Markdown (.md) document.";
                    return false;
                }
                string document = ValidateDocumentPath(root, relativePath);
                if (!File.Exists(document))
                {
                    detail = "The primary Game Design Document is missing: " + relativePath + ". Restore it or import another document.";
                    return false;
                }
                ReadText(ReadBounded(document), "The primary Game Design Document");
                detail = "Primary game context: " + relativePath;
                return true;
            }
            catch (Exception exception)
            {
                detail = "Game Design Document needs attention: " + exception.Message;
                return false;
            }
        }

        /// <summary>Admits a Unity project root only if its required folders exist and its path is unlinked.</summary>
        /// <param name="root">The absolute project path to check.</param>
        /// <returns>The normalized project root.</returns>
        private static string ValidateRoot(string root)
        {
            if (string.IsNullOrWhiteSpace(root) || !Path.IsPathRooted(root)) throw new InvalidOperationException("Select a valid absolute Unity project root.");
            root = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            CheckAbsolutePath(root);
            foreach (string folder in new[] { "Assets", "Packages", "ProjectSettings" })
                if (!Directory.Exists(ForgeProjectLayout.SafePath(root, folder)))
                    throw new InvalidOperationException("Build Forge needs a Unity project containing Assets, Packages and ProjectSettings: " + root);
            return root;
        }

        /// <summary>Rejects hidden, linked, replaceable-guidance or missing inputs before import.</summary>
        /// <param name="path">The selected absolute Markdown source.</param>
        /// <returns>The validated absolute source path.</returns>
        private static string ValidateSourcePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !Path.IsPathRooted(path)) throw new InvalidOperationException("Select an existing Markdown (.md) Game Design Document.");
            string full = Path.GetFullPath(path);
            CheckAbsolutePath(full);
            ValidateFileName(Path.GetFileName(full));
            if (full.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Any(segment => (string.Equals(segment, "GeurtsGameForgeCommandments", StringComparison.OrdinalIgnoreCase) || string.Equals(segment, "GeurtsGameForgeDocumentation", StringComparison.OrdinalIgnoreCase))))
                throw new InvalidOperationException("Select a project-authored document outside GeurtsGameForgeCommandments; that folder contains replaceable technical guidance.");
            if (!File.Exists(full)) throw new InvalidOperationException("The selected Game Design Document does not exist: " + full);
            CheckVisible(full);
            return full;
        }

        /// <summary>Checks a registered design path for containment, existence-independent visibility and reparse points.</summary>
        /// <param name="root">The selected Unity project root.</param>
        /// <param name="relative">The registered project-relative document path.</param>
        /// <returns>The validated absolute document path.</returns>
        private static string ValidateDocumentPath(string root, string relative)
        {
            ValidateDocumentReference(relative);
            string path = ForgeProjectLayout.SafePath(root, relative);
            string current = root;
            foreach (string part in relative.Split('/'))
            {
                current = Path.Combine(current, part);
                CheckVisible(current);
            }
            return path;
        }

        // This lexical check is deliberately independent of disk state. Full containment, link and
        // visibility checks still run in ValidateDocumentPath before reading or importing a document.
        /// <summary>Checks the supported manifest path syntax independently of the current file state.</summary>
        /// <param name="relative">The proposed project-relative document path.</param>
        private static void ValidateDocumentReference(string relative)
        {
            if (relative == null || !relative.StartsWith(DesignFolder + "/", StringComparison.Ordinal) ||
                relative.Contains('\\') || relative.IndexOf('`') >= 0 || relative.Any(char.IsControl) ||
                relative.Split('/').Any(part => string.IsNullOrWhiteSpace(part) || part == "." || part == ".." ||
                    part.EndsWith(".", StringComparison.Ordinal) || part.EndsWith(" ", StringComparison.Ordinal) ||
                    part.IndexOfAny(new[] { ':', '*', '?', '"', '<', '>', '|', '\0' }) >= 0))
                throw new InvalidOperationException("The primary document must use an unambiguous project-relative Markdown path inside Docs/GameDesign/.");
            ValidateFileName(Path.GetFileName(relative));
        }

        /// <summary>Rejects invalid Markdown file names, routing-index aliases and reserved Windows names.</summary>
        /// <param name="name">The exact selected filename.</param>
        private static void ValidateFileName(string name)
        {
            if (!string.Equals(Path.GetExtension(name), ".md", StringComparison.OrdinalIgnoreCase) || name.IndexOf('`') >= 0 || name.Any(char.IsControl))
                throw new InvalidOperationException("Import a Markdown (.md) text document with a filename that has no backticks or control characters.");
            if (string.Equals(name, "GameDesignManifest.md", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("GameDesignManifest.md is the routing index and cannot be imported as a Game Design Document.");
            if (Regex.IsMatch(name, @"^(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])\.", RegexOptions.IgnoreCase))
                throw new InvalidOperationException("The selected filename is reserved by Windows. Rename it before importing.");
        }

        /// <summary>Tests a folder boundary without matching a neighboring name prefix.</summary>
        /// <param name="path">The absolute path to inspect.</param>
        /// <param name="folder">The absolute containing folder.</param>
        /// <returns>Whether the path is below the folder.</returns>
        private static bool IsWithin(string path, string folder) => path.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);

        /// <summary>Reads and rechecks only the routing manifest and its explicitly declared primary document.</summary>
        /// <param name="root">The selected Unity project root.</param>
        /// <param name="maximumBytes">The per-file naming context bound.</param>
        /// <returns>The approved relative path, full decoded texts and exact raw-byte identity.</returns>
        internal static (string Path, string ManifestText, string Text, string Identity) ReadPrimaryContext(string root, int maximumBytes)
        {
            root = ValidateRoot(root);
            string manifestPath = ForgeProjectLayout.SafePath(root, ManifestPath);
            if (!File.Exists(manifestPath)) throw new InvalidOperationException("Project-aware Codex naming needs a primary Game Design Document. In Angels, import a Markdown document and choose its primary; " + ManifestPath + " is missing.");
            byte[] manifestBytes = ReadBounded(manifestPath, maximumBytes, "The Game Design manifest exceeds the 256 KiB naming-context bound.");
            string manifest = ReadText(manifestBytes, "The Game Design manifest").Text;
            var primary = ReadSection(root, manifest, true); ReadImports(manifest);
            if (primary.Path == null) throw new InvalidOperationException("Choose the primary Game Design Document in Angels before enabling project-aware Codex naming.");
            string document = ValidateDocumentPath(root, primary.Path);
            byte[] bytes = ReadBounded(document, maximumBytes, "The primary Game Design Document exceeds 256 KiB. Reduce its size before reviewing naming; context is never truncated.");
            string text = ReadText(bytes, "The primary Game Design Document").Text;
            // Use a single bounded buffer for both exact rechecks. Hash only the original admitted snapshots.
            var buffer = new byte[Math.Min(ComparisonBufferBytes, Math.Max(manifestBytes.Length, bytes.Length))];
            if (!FileMatches(ForgeProjectLayout.SafePath(root, ManifestPath), manifestBytes, buffer) ||
                !FileMatches(ValidateDocumentPath(root, primary.Path), bytes, buffer))
                throw new InvalidOperationException("The primary game-design context changed while it was being read. Review a fresh baseline.");
            return (primary.Path, manifest, text, ManifestPath + ":" + AngelsCodexNaming.BytesHash(manifestBytes) + "\n" + primary.Path + ":" + AngelsCodexNaming.BytesHash(bytes));
        }

        /// <summary>Opens a validated regular file for a fresh expected-byte comparison.</summary>
        /// <param name="path">The validated absolute file path.</param>
        /// <param name="expected">The complete previously read file bytes.</param>
        /// <param name="buffer">Reusable comparison storage.</param>
        /// <returns>Whether the file still contains exactly the expected bytes.</returns>
        private static bool FileMatches(string path, byte[] expected, byte[] buffer)
        {
            using var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            return MatchesExpectedBytes(input, expected, buffer);
        }

        /// <summary>Compares every expected byte from the start of an open file without copying the entire file.</summary>
        /// <param name="input">The seekable file stream positioned at its start.</param>
        /// <param name="expected">The complete previously read file bytes.</param>
        /// <param name="buffer">Nonempty reusable storage when the file is nonempty.</param>
        /// <returns>Whether the stream ended immediately after the expected bytes.</returns>
        internal static bool MatchesExpectedBytes(Stream input, byte[] expected, byte[] buffer)
        {
            if (input.Length != expected.Length) return false;
            int offset = 0;
            while (offset < expected.Length)
            {
                int count = input.Read(buffer, 0, Math.Min(buffer.Length, expected.Length - offset));
                if (count == 0 || !buffer.AsSpan(0, count).SequenceEqual(expected.AsSpan(offset, count))) return false;
                offset += count;
            }
            return input.ReadByte() == -1;
        }

        /// <summary>Rejects a hidden file or folder even if it has a supported name.</summary>
        /// <param name="path">The absolute file or directory path.</param>
        private static void CheckVisible(string path)
        {
            if (Path.GetFileName(path).StartsWith(".", StringComparison.Ordinal))
                throw new InvalidOperationException("Game Design documents must be visible to documentation tools. Rename the hidden file or folder: " + path);
            try
            {
                if ((File.GetAttributes(path) & FileAttributes.Hidden) != 0)
                    throw new InvalidOperationException("Game Design documents must be visible to documentation tools. Unhide the file or folder: " + path);
            }
            catch (FileNotFoundException) { }
            catch (DirectoryNotFoundException) { }
        }

        /// <summary>Rejects link and reparse attributes on a selected absolute path and its parents.</summary>
        /// <param name="path">The absolute path to validate.</param>
        private static void CheckAbsolutePath(string path)
        {
            for (string current = path; !string.IsNullOrEmpty(current); current = Path.GetDirectoryName(current))
            {
                try
                {
                    if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                        throw new InvalidOperationException("Build Forge cannot follow a linked file or folder: " + current);
                }
                catch (FileNotFoundException) { }
                catch (DirectoryNotFoundException) { }
            }
        }

        /// <summary>Creates a contained import directory after rejecting a linked root or a blocking file.</summary>
        /// <param name="root">The selected Unity project root.</param>
        /// <param name="relative">The exact project-relative directory.</param>
        private static void EnsureDirectory(string root, string relative)
        {
            CheckAbsolutePath(root);
            string path = ForgeProjectLayout.SafePath(root, relative);
            if (File.Exists(path)) throw new InvalidOperationException("A file blocks the Game Design folder: " + relative);
            Directory.CreateDirectory(path);
        }

        // Preserve bytes outside our own section, including BOM and mixed newline conventions.
        /// <summary>Retains the encoding, preamble and raw bytes needed to edit only the owned text ranges.</summary>
        private sealed class TextFile
        {
            internal byte[] Bytes;
            internal Encoding Encoding;
            internal int Preamble;
            internal string Text;
            /// <summary>Replaces a character range while copying all other original bytes exactly.</summary>
            /// <param name="start">The character offset of the managed range.</param>
            /// <param name="length">The length of that range in characters.</param>
            /// <param name="replacement">The replacement text in the retained encoding.</param>
            /// <returns>A new complete byte snapshot.</returns>
            internal byte[] Replace(int start, int length, string replacement)
            {
                int prefix = Preamble + Encoding.GetByteCount(Text.Substring(0, start));
                int suffix = prefix + Encoding.GetByteCount(Text.Substring(start, length));
                byte[] insert = Encoding.GetBytes(replacement);
                var result = new byte[prefix + insert.Length + Bytes.Length - suffix];
                Buffer.BlockCopy(Bytes, 0, result, 0, prefix);
                Buffer.BlockCopy(insert, 0, result, prefix, insert.Length);
                Buffer.BlockCopy(Bytes, suffix, result, prefix + insert.Length, Bytes.Length - suffix);
                return result;
            }
        }

        /// <summary>Decodes supported UTF-8 or BOM-marked UTF-16 Markdown and rejects binary or unreadable content.</summary>
        /// <param name="bytes">The exact source bytes.</param>
        /// <param name="label">The file role used to identify a validation error.</param>
        /// <returns>The decoded text and original encoding information.</returns>
        private static TextFile ReadText(byte[] bytes, string label)
        {
            if (bytes.Length >= 4 && ((bytes[0] == 0xff && bytes[1] == 0xfe && bytes[2] == 0 && bytes[3] == 0) ||
                (bytes[0] == 0 && bytes[1] == 0 && bytes[2] == 0xfe && bytes[3] == 0xff)))
                throw new InvalidOperationException(label + " uses unsupported UTF-32. Save it as UTF-8 or BOM-marked UTF-16.");
            Encoding encoding = new UTF8Encoding(false, true);
            int preamble = 0;
            if (bytes.Length >= 3 && bytes[0] == 0xef && bytes[1] == 0xbb && bytes[2] == 0xbf) preamble = 3;
            else if (bytes.Length >= 2 && bytes[0] == 0xff && bytes[1] == 0xfe) { encoding = new UnicodeEncoding(false, true, true); preamble = 2; }
            else if (bytes.Length >= 2 && bytes[0] == 0xfe && bytes[1] == 0xff) { encoding = new UnicodeEncoding(true, true, true); preamble = 2; }
            string text;
            try { text = encoding.GetString(bytes, preamble, bytes.Length - preamble); }
            catch (DecoderFallbackException exception) { throw new InvalidOperationException(label + " is not valid UTF-8 or BOM-marked UTF-16 text.", exception); }
            if (string.IsNullOrWhiteSpace(text) || text.Any(character => char.IsControl(character) && character != '\r' && character != '\n' && character != '\t'))
                throw new InvalidOperationException(label + " must contain readable Markdown text, with no binary control characters.");
            return new TextFile { Bytes = bytes, Encoding = encoding, Preamble = preamble, Text = text };
        }

        /// <summary>Carries the character range and admitted paths of a managed manifest section.</summary>
        private sealed class Section
        {
            internal int Start;
            internal int Length;
            internal string Path;
            internal string[] Paths = Array.Empty<string>();
        }

        /// <summary>Checks the primary routing block, its exact supported payload and optional target path.</summary>
        /// <param name="root">The selected Unity project root.</param>
        /// <param name="text">The decoded routing manifest.</param>
        /// <param name="checkDocument">Whether to validate the referenced target on disk.</param>
        /// <returns>The managed block and its single declared route, when present.</returns>
        private static Section ReadSection(string root, string text, bool checkDocument = true)
        {
            var index = FindBlock(text, "GEURTS-GDD-MANIFEST", IndexBegin, IndexEnd);
            var primary = FindBlock(text, "GEURTS-GDD-PRIMARY", PrimaryBegin, PrimaryEnd);
            if (primary.Length == 0)
            {
                if (text.Contains(PrimaryLabel)) throw new InvalidOperationException("The manifest has an unmanaged primary-document declaration. Resolve it before importing.");
                if (IsInsideFence(text, text.Length)) throw new InvalidOperationException("Close the manifest's Markdown code fence before importing a primary Game Design Document.");
                return primary;
            }
            if (index.Length > 0 && primary.Start < index.Start + index.Length && primary.Start + primary.Length > index.Start)
                throw new InvalidOperationException("The primary Game Design section must be outside the managed document index.");
            string block = text.Substring(primary.Start, primary.Length);
            var match = Regex.Match(block, @"(?:\A|\r\n|\n|\r)\*\*Primary document:\*\* `([^`\r\n]+)`(?=\r\n|\n|\r|\z)");
            if (!match.Success) throw new InvalidOperationException("The primary Game Design section has no valid primary-document path.");
            primary.Path = match.Groups[1].Value;
            ValidateDocumentReference(primary.Path);
            if (!new[] { RenderPrimary(primary.Path, "\n"), RenderPrimary(primary.Path, "\n", false) }
                    .Any(expected => NormalizeNewlines(block) == expected || NormalizeNewlines(block) == expected.Replace("GeurtsGameForgeCommandments/", "GeurtsGameForgeDocumentation/")) ||
                text.Remove(primary.Start, primary.Length).Contains(PrimaryLabel))
                throw new InvalidOperationException("The primary Game Design section is modified or ambiguous. Preserve manual notes outside its markers and resolve the section before importing.");
            if (checkDocument) ValidateDocumentPath(root, primary.Path);
            return primary;
        }

        /// <summary>Finds one complete managed marker pair outside Markdown fences and rejects ambiguous copies.</summary>
        /// <param name="text">The full decoded manifest.</param>
        /// <param name="token">The marker family used to detect malformed copies.</param>
        /// <param name="begin">The exact supported opening marker.</param>
        /// <param name="end">The exact supported closing marker.</param>
        /// <returns>The managed character range, or an empty range when absent.</returns>
        private static Section FindBlock(string text, string token, string begin, string end)
        {
            int occurrences = Regex.Matches(text, Regex.Escape(token), RegexOptions.IgnoreCase).Count;
            if (occurrences == 0) return new Section();
            var matches = Regex.Matches(text, @"(?:\A|(?<=\n)|(?<=\r))" + Regex.Escape(begin) + @"(?:\r\n|\n|\r)[\s\S]*?(?<=\n|\r)" + Regex.Escape(end) + @"(?=\r\n|\n|\r|\z)");
            if (occurrences != 2 || matches.Count != 1)
                throw new InvalidOperationException("The manifest contains malformed, duplicate or unsupported " + token + " markers. Resolve them before importing.");
            var match = matches[0];
            if (IsInsideFence(text, match.Index)) throw new InvalidOperationException("Game Design routing markers cannot appear inside a Markdown code fence.");
            return new Section { Start = match.Index, Length = match.Length };
        }

        /// <summary>Tracks Markdown fence state up to a potential routing marker.</summary>
        /// <param name="text">The decoded manifest.</param>
        /// <param name="position">The exclusive character offset to inspect.</param>
        /// <returns>Whether the inspected prefix ends within a fence.</returns>
        private static bool IsInsideFence(string text, int position)
        {
            char fence = '\0';
            int size = 0;
            foreach (string line in NormalizeNewlines(text.Substring(0, position)).Split('\n'))
            {
                var match = Regex.Match(line, @"^ {0,3}(`{3,}|~{3,})");
                if (!match.Success) continue;
                string marker = match.Groups[1].Value;
                if (fence == '\0') { fence = marker[0]; size = marker.Length; }
                else if (marker[0] == fence && marker.Length >= size && string.IsNullOrWhiteSpace(line.Substring(match.Length))) fence = '\0';
            }
            return fence != '\0';
        }

        /// <summary>Renders the selected installed authority while retaining the exact historical primary-section format for old copies.</summary>
        private static string RenderPrimary(string path, string newline, bool singleEntry = true) => string.Join(newline, new[]
        {
            PrimaryBegin, "## Primary Game Design Document", "", PrimaryLabel + path + "`", "",
            "This document is the primary source of context about the game.",
            singleEntry ? "Technical design and implementation guidance remains authoritative in `GeurtsGameForgeCommandments/`, entered through its single `AGENTS.md` startup authority."
                : "Technical design and implementation guidance remains authoritative in `GeurtsGameForgeCommandments/`, entered through `AI_READ_FIRST.md` and its manifest.",
            PrimaryEnd
        });

        /// <summary>Normalizes newline conventions for exact managed block comparisons.</summary>
        /// <param name="text">The text to compare.</param>
        /// <returns>Equivalent text with line-feed separators.</returns>
        private static string NormalizeNewlines(string text) => text.Replace("\r\n", "\n").Replace('\r', '\n');
        /// <summary>Uses the first authored newline style for managed text inserted into the manifest.</summary>
        /// <param name="text">The original decoded manifest.</param>
        /// <returns>Its first newline sequence, or a line feed for single-line content.</returns>
        private static string FindNewline(string text) => Regex.Match(text, "\\r\\n|\\n|\\r") is Match match && match.Success ? match.Value : "\n";

        // An adjacent-volume staging file enables atomic promotion. No backup or rollback is performed.
        /// <summary>Stages owned replacement bytes and promotes them only after an exact destination recheck.</summary>
        /// <param name="root">The selected Unity root.</param>
        /// <param name="relative">The reviewed project-relative destination.</param>
        /// <param name="bytes">The full replacement bytes.</param>
        /// <param name="expected">The expected existing bytes, or null if the destination must be absent.</param>
        /// <param name="replace">Optional isolated promotion seam.</param>
        /// <param name="pause">Optional isolated retry delay seam.</param>
        internal static void AtomicWrite(string root, string relative, byte[] bytes, byte[] expected,
            Action<string, string> replace = null, Action<int> pause = null)
        {
            string temporaryRelative = ".geurts-gdd-import-" + Guid.NewGuid().ToString("N") + ".tmp";
            string temporary = ForgeProjectLayout.SafePath(root, temporaryRelative);
            bool created = false;
            try
            {
                CheckAbsolutePath(root);
                using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    created = true;
                    output.Write(bytes, 0, bytes.Length);
                    output.Flush(true);
                }
                CheckAbsolutePath(root);
                temporary = ForgeProjectLayout.SafePath(root, temporaryRelative);
                string destination = ForgeProjectLayout.SafePath(root, relative);
                if (expected == null)
                {
                    if (File.Exists(destination) || Directory.Exists(destination)) throw new InvalidOperationException("A file or folder appeared during import: " + relative + ". Its content was preserved.");
                    File.Move(temporary, destination);
                }
                else
                {
                    // Retry only Windows 1175 while both complete files remain. Each retry opens
                    // a fresh expected-byte guard; another writer or changed path stops promotion.
                    var buffer = new byte[Math.Min(ComparisonBufferBytes, expected.Length)];
                    for (int attempt = 0; ; attempt++)
                    {
                        CheckAbsolutePath(root);
                        temporary = ForgeProjectLayout.SafePath(root, temporaryRelative);
                        destination = ForgeProjectLayout.SafePath(root, relative);
                        try
                        {
                            // Disallow in-place writers during the final byte check and replacement.
                            using (var current = new FileStream(destination, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete))
                            {
                                if (!MatchesExpectedBytes(current, expected, buffer))
                                    throw new InvalidOperationException("The file changed during import: " + relative + ". Its current content was preserved; try again.");
                                ForgeProjectLayout.SafePath(root, relative);
                                if (replace == null) File.Replace(temporary, destination, null);
                                else replace(temporary, destination);
                            }
                            break;
                        }
                        catch (IOException error) when ((error.HResult & 0xffff) == 1175 && attempt < 4 && File.Exists(temporary) && File.Exists(destination))
                        {
                            (pause ?? System.Threading.Thread.Sleep)(20);
                        }
                    }
                }
                created = false;
            }
            finally
            {
                if (created)
                {
                    // A changed path is not permission to delete a file outside the validated project.
                    try { CheckAbsolutePath(root); File.Delete(ForgeProjectLayout.SafePath(root, temporaryRelative)); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                    catch (InvalidOperationException) { }
                }
            }
        }
    }
}

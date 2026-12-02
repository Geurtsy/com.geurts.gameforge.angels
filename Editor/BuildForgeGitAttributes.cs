// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
#if UNITY_EDITOR_WIN
using System.ComponentModel;
using System.Runtime.InteropServices;
using FileTime = System.Runtime.InteropServices.ComTypes.FILETIME;
using Microsoft.Win32.SafeHandles;
#endif

using Geurts.GameForge.God.Editor;

namespace Geurts.GameForge.Angels.Editor
{
    /// <summary>Installs the documentation-owned FMOD attributes by preserving existing bytes and appending only.</summary>
    internal static class BuildForgeGitAttributes
    {
        internal const string TechniquePath = "GeurtsTechniques/GeurtsGitAttributesTechnique.md";
        internal const string DocumentationPath = "GeurtsGameForgeCommandments/" + TechniquePath;
        private const string TemplateVersion = "1.0.1";
        private const string PayloadHash = "d051cf466ba5bffc055905a79ae76f93a60e27a3dbb8fcd16b968bb80c3e3d2d";
        private static readonly UTF8Encoding _utf8 = new UTF8Encoding(false, true);

        /// <summary>Checks whether the last two effective rules match the approved FMOD pair without writing.</summary>
        /// <param name="root">Explicit Unity project root containing the managed template and attributes target.</param>
        /// <param name="detail">Actionable completion or installation message.</param>
        /// <returns>True if both approved rules are effective at the end of the root file.</returns>
        internal static bool Complete(string root, out string detail)
        {
            string payload = ReadPayload(root);
            string target = Target(root);
            if (!File.Exists(target))
            {
                detail = "Install the FMOD LF rules in the project-root .gitattributes. Existing attributes are preserved.";
                return false;
            }
            bool complete = HasFinalRules(Decode(ReadBounded(target)), payload);
            detail = complete ? "The final .gitattributes rules preserve LF for FMOD bundles and Info.plist files." :
                "Add the FMOD LF rules after existing attributes. Earlier rules and comments will be preserved.";
            return complete;
        }

        /// <summary>Reads the current bounded target bytes for review, or null when the target is missing.</summary>
        /// <param name="root">Explicit Unity project root.</param>
        internal static byte[] TargetSnapshot(string root) { string target = Target(root); return File.Exists(target) ? ReadBounded(target) : null; }
        /// <summary>Returns the approved LF-normalized rule pair from the project's validated Commandments copy.</summary>
        /// <param name="root">Explicit Unity project root containing managed documentation.</param>
        internal static string ApprovedPayload(string root) => ReadPayload(root);
        /// <summary>Installs the approved rules only while the reviewed target and guidance still match.</summary>
        /// <param name="root">Explicit Unity project root.</param>
        /// <param name="reviewedTarget">Exact target bytes during review, or null if it was missing.</param>
        /// <param name="reviewedPayload">Approved rule text shown during review.</param>
        /// <returns>The result of the verified append or no-op.</returns>
        internal static string InstallReviewed(string root, byte[] reviewedTarget, string reviewedPayload)
        {
            byte[] current = TargetSnapshot(root);
            if (reviewedTarget == null ? current != null : current == null || !current.SequenceEqual(reviewedTarget)) throw ChangedTarget();
            if (ReadPayload(root) != reviewedPayload) throw new IOException("Approved attributes guidance changed after review. Existing target was preserved.");
            return Install(root, reviewedTarget, true);
        }
        /// <summary>Creates or appends the approved rules for an explicitly invoked installation.</summary>
        /// <param name="root">Explicit Unity project root.</param>
        /// <returns>The result of the verified append or no-op.</returns>
        internal static string Install(string root) => Install(root, null, false);
        /// <summary>Appends the missing rule pair with an exclusive writer and verifies the result.</summary>
        /// <param name="root">Explicit Unity project root.</param>
        /// <param name="reviewedTarget">Previously reviewed target bytes, or null to represent absence.</param>
        /// <param name="reviewed">Whether current content must match a reviewed snapshot.</param>
        /// <returns>The verified installation or existing completion result.</returns>
        private static string Install(string root, byte[] reviewedTarget, bool reviewed)
        {
            string payload = ReadPayload(root);
            string target = Target(root);
            byte[] before = File.Exists(target) ? ReadBounded(target) : null;
            if (reviewed && (reviewedTarget == null ? before != null : before == null || !before.SequenceEqual(reviewedTarget))) throw ChangedTarget();
            string existing = before == null ? "" : Decode(before);
            if (HasFinalRules(existing, payload)) return "FMOD .gitattributes rules are already verified; no file was changed.";

            // Keep existing encoding/BOM/newlines byte-for-byte. New files use the Windows authoring convention.
            string newline = existing.Contains("\r\n") ? "\r\n" : existing.Contains("\n") ? "\n" : "\r\n";
            string separator = existing.Length > 0 && !existing.EndsWith("\n", StringComparison.Ordinal) &&
                !existing.EndsWith("\r", StringComparison.Ordinal) ? newline : "";
            byte[] addition = _utf8.GetBytes(separator + payload.Replace("\n", newline));
            Target(root); // Recheck containment and links immediately before opening the exact target.
            using (var stream = new FileStream(target, before == null ? FileMode.CreateNew : FileMode.Open,
                FileAccess.ReadWrite, FileShare.None))
            {
                if (before != null)
                {
                    if (stream.Length != before.Length) throw ChangedTarget();
                    byte[] current = new byte[before.Length];
                    int read = 0;
                    while (read < current.Length)
                    {
                        int count = stream.Read(current, read, current.Length - read);
                        if (count == 0) throw ChangedTarget();
                        read += count;
                    }
                    if (!current.SequenceEqual(before)) throw ChangedTarget();
#if UNITY_EDITOR_WIN
                    RequireSingleLink(stream.SafeFileHandle);
#endif
                }
                stream.Seek(0, SeekOrigin.End);
                stream.Write(addition, 0, addition.Length);
                stream.Flush();
            }
            if (!Complete(root, out string detail)) throw new IOException(detail);
            return before == null ? "Created and verified FMOD .gitattributes rules." :
                "Added and verified FMOD .gitattributes rules; all existing bytes were preserved.";
        }

        /// <summary>Reports that the target changed during review or before the exclusive write.</summary>
        private static IOException ChangedTarget() => new IOException(".gitattributes changed during setup. Recheck and try again; it was preserved.");

        /// <summary>Resolves the contained target and refuses reparse points and an occupying directory.</summary>
        /// <param name="root">Explicit Unity project root.</param>
        /// <returns>The resolved root .gitattributes path.</returns>
        private static string Target(string root)
        {
            if (!Directory.Exists(root)) throw new DirectoryNotFoundException("The Unity project root is missing.");
            string target = ForgeProjectLayout.SafePath(root, ".gitattributes");
            if (Directory.Exists(target)) throw new IOException("A folder occupies .gitattributes. Move it before installing the file.");
            return target;
        }

        /// <summary>Decodes attributes and guidance as strict UTF-8 with a permitted leading BOM.</summary>
        /// <param name="bytes">Exact file bytes.</param>
        /// <returns>The decoded text, with invalid text reported before any write.</returns>
        private static string Decode(byte[] bytes)
        {
            int offset = bytes.Length >= 3 && bytes[0] == 0xef && bytes[1] == 0xbb && bytes[2] == 0xbf ? 3 : 0;
            try
            {
                string text = _utf8.GetString(bytes, offset, bytes.Length - offset);
                if (text.Contains('\0')) throw new DecoderFallbackException();
                return text;
            }
            catch (DecoderFallbackException error)
            {
                throw new InvalidOperationException("The attributes file or template must be valid UTF-8 text. Review its encoding; existing content was preserved.", error);
            }
        }

        /// <summary>Compares only the final two nonblank and noncomment rules in ordinal order.</summary>
        /// <param name="text">Previously decoded valid attributes text.</param>
        /// <param name="payload">Validated two-line rule pair with exactly one terminal LF.</param>
        /// <returns>True if the effective suffix matches the rule pair.</returns>
        internal static bool HasFinalRules(string text, string payload)
        {
            ReadOnlySpan<char> remaining = text.AsSpan();
            int separator = payload.IndexOf('\n');
            return TryTakeRule(ref remaining, out var last) &&
                last.SequenceEqual(payload.AsSpan(separator + 1, payload.Length - separator - 2)) &&
                TryTakeRule(ref remaining, out var first) &&
                first.SequenceEqual(payload.AsSpan(0, separator));
        }

        /// <summary>Finds the last effective rule and leaves preceding text for the next lookup.</summary>
        /// <param name="remaining">Unprocessed attributes text, shortened after each examined line.</param>
        /// <param name="rule">Trimmed rule when one remains.</param>
        /// <returns>True when a nonblank line not beginning with a comment marker was found.</returns>
        private static bool TryTakeRule(ref ReadOnlySpan<char> remaining, out ReadOnlySpan<char> rule)
        {
            // Treat either newline character as a delimiter. A CRLF pair yields a skipped empty slice.
            while (!remaining.IsEmpty)
            {
                int newline = remaining.LastIndexOfAny('\r', '\n');
                rule = remaining.Slice(newline + 1).Trim();
                remaining = remaining.Slice(0, Math.Max(newline, 0));
                if (!rule.IsEmpty && rule[0] != '#') return true;
            }
            rule = default;
            return false;
        }

#if UNITY_EDITOR_WIN
        /// <summary>Refuses an existing file with another filename before appending to its exclusive handle.</summary>
        /// <param name="handle">Handle of the existing file opened with exclusive access.</param>
        private static void RequireSingleLink(SafeFileHandle handle)
        {
            if (!GetFileInformationByHandle(handle, out var information))
                throw new IOException("Could not verify the .gitattributes link count. The file was preserved.",
                    new Win32Exception(Marshal.GetLastWin32Error()));
            if (information.LinkCount != 1)
                throw new IOException("Cannot append to a linked .gitattributes file. Replace the link with an independent copy and try again.");
        }

        /// <summary>Provides the Windows file attributes and link count for the same opened file.</summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct FileInformation
        {
            internal uint Attributes;
            internal FileTime CreationTime;
            internal FileTime LastAccessTime;
            internal FileTime LastWriteTime;
            internal uint VolumeSerialNumber;
            internal uint FileSizeHigh;
            internal uint FileSizeLow;
            internal uint LinkCount;
            internal uint FileIndexHigh;
            internal uint FileIndexLow;
        }

        /// <summary>Queries Windows metadata without reopening the selected project path.</summary>
        /// <param name="handle">Open Windows file handle.</param>
        /// <param name="information">Native file metadata when the call succeeds.</param>
        /// <returns>True when Windows could read that file's metadata.</returns>
        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetFileInformationByHandle(SafeFileHandle handle, out FileInformation information);
#endif

        /// <summary>Reads an attributes snapshot inside the supported size limit.</summary>
        /// <param name="path">Resolved local attributes path.</param>
        /// <returns>The original bytes, including any BOM and newline style.</returns>
        private static byte[] ReadBounded(string path)
        {
            if (new FileInfo(path).Length > 4 * 1024 * 1024) throw new IOException("Selected attributes exceed 4 MiB.");
            return File.ReadAllBytes(path);
        }
        /// <summary>Validates the registered template's exact marker, identity and approved payload bytes.</summary>
        /// <param name="root">Explicit Unity project root containing the managed Commandments copy.</param>
        /// <returns>The approved rule pair with LF newlines.</returns>
        private static string ReadPayload(string root)
        {
            string path = ForgeProjectLayout.SafePath(root, DocumentationPath);
            if (!File.Exists(path)) throw new InvalidOperationException("Update Geurts Game Forge Commandments to 0.28.1 or later to install the FMOD .gitattributes template.");
            string text = Decode(Geurts.GameForge.God.Editor.CommandmentsIntegration.ReadLocalBytes(root, TechniquePath)).Replace("\r\n", "\n").Replace('\r', '\n');
            var match = Regex.Match(text, "(?ms)^<!-- GEURTS-GITATTRIBUTES-BEGIN version=\"(?<Version>[0-9]+\\.[0-9]+\\.[0-9]+)\" target=\"\\.gitattributes\" sha256=\"(?<Hash>[0-9a-f]{64})\" -->\\n```gitattributes\\n(?<Payload>.*?)^```\\n<!-- GEURTS-GITATTRIBUTES-END -->\\n?\\z");
            string registeredVersion;
            try { registeredVersion = CommandmentsPackageRegistry.Read(root).GetVersion(TechniquePath); }
            catch (InvalidDataException error)
            {
                throw new InvalidOperationException("The installed Commandments registry is invalid or unsupported. Update Documentation; existing attributes were preserved.", error);
            }
            bool versionsMatch = Regex.IsMatch(text, @"(?m)^\*\*Version:\*\* " + Regex.Escape(TemplateVersion) + "$") && registeredVersion == TemplateVersion;
            string payload = match.Groups["Payload"].Value;
            string hash;
            using (var sha = SHA256.Create()) hash = BitConverter.ToString(sha.ComputeHash(_utf8.GetBytes(payload))).Replace("-", "").ToLowerInvariant();
            if (!match.Success || !versionsMatch || match.Groups["Version"].Value != TemplateVersion ||
                match.Groups["Hash"].Value != PayloadHash || hash != PayloadHash ||
                Regex.Matches(text, "GEURTS-GITATTRIBUTES-BEGIN").Count != 1 || Regex.Matches(text, "GEURTS-GITATTRIBUTES-END").Count != 1)
                throw new InvalidOperationException("The installed FMOD .gitattributes template is invalid or unsupported. Update Documentation; existing attributes were preserved.");
            return payload;
        }
    }
}

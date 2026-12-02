// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.

using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

using Geurts.GameForge.God.Editor;

namespace Geurts.GameForge.Angels.Editor
{
    /// <summary>Loads the versioned Git ignore template from one validated local Commandments copy.</summary>
    internal static class GitIgnoreTemplateReader
    {
        internal const string TechniquePath = "GeurtsTechniques/GeurtsGitIgnoreTechnique.md";
        internal const string TemplateVersion = "1.0.1";
        internal const string TemplateSha256 = "4d9408d141d128225e02615c7e72031d53153f5dfcc9427305a6c651689008d4";
        private const string LegacyTemplateVersion = "1.0.0";
        private const string LegacyTemplateSha256 = "7223a9449718942d3a5cad00cf4d4e0dee9c89eb64951541fa4ebfb803acb45b";
        private const string BeginMarker = "<!-- GEURTS-GITIGNORE-BEGIN";
        private const string EndMarker = "<!-- GEURTS-GITIGNORE-END -->";
        private static readonly UTF8Encoding _utf8 = new UTF8Encoding(false, true);

        /// <summary>Validates the approved Git ignore payload against God's local documentation authority.</summary>
        /// <param name="projectRoot">Explicit Unity project root.</param>
        /// <returns>The exact approved LF-normalized UTF-8 bytes.</returns>
        internal static byte[] Load(string projectRoot)
        {
            string document = ReadDocumentationFile(projectRoot, TechniquePath);
            string version = CommandmentsPackageRegistry.Read(projectRoot).GetVersion(TechniquePath);
            return Extract(document, version);
        }

        // The approved source originally used CRLF. Check its logical text without rewriting user bytes.
        /// <summary>Compares existing UTF-8 bytes against the approved payload, accepting equivalent line endings.</summary>
        /// <param name="contents">Bytes from the existing Git ignore file.</param>
        /// <param name="approvedPayload">Validated UTF-8 payload with LF line endings.</param>
        /// <returns>True when the exact or newline-normalized bytes match.</returns>
        internal static bool MatchesApprovedPayload(byte[] contents, byte[] approvedPayload)
        {
            if (contents.AsSpan().SequenceEqual(approvedPayload)) return true;

            // CR and LF are single-byte UTF-8 characters. Comparing against the validated
            // payload rejects every other difference, including invalid UTF-8 and a BOM.
            int payloadIndex = 0;
            for (int index = 0; index < contents.Length; index++)
            {
                byte value = contents[index];
                if (value == '\r')
                {
                    if (index + 1 < contents.Length && contents[index + 1] == '\n') index++;
                    value = (byte)'\n';
                }
                if (payloadIndex == approvedPayload.Length || value != approvedPayload[payloadIndex]) return false;
                payloadIndex++;
            }
            return payloadIndex == approvedPayload.Length;
        }

        /// <summary>Checks the selected Git ignore version, region, terminal newline, and frozen payload identity.</summary>
        /// <param name="document">Complete local Git Ignore Technique text.</param>
        /// <param name="registeredVersion">Version selected by the validated Commandments registry.</param>
        /// <returns>The exact accepted payload bytes.</returns>
        private static byte[] Extract(string document, string registeredVersion)
        {
            document = Normalize(document);
            MatchCollection versions = Regex.Matches(document, @"(?m)^\*\*Version:\*\*[ \t]*([^\n]+)$");
            if (versions.Count != 1 || versions[0].Groups[1].Value.Trim() != registeredVersion)
            {
                throw InvalidTemplate("The technique and manifest must select the same approved template version.");
            }

            string version = versions[0].Groups[1].Value.Trim();
            string approvedHash;
            int approvedLineCount;
            switch (version)
            {
                case TemplateVersion:
                    approvedHash = TemplateSha256;
                    approvedLineCount = 404;
                    break;
                case LegacyTemplateVersion:
                    approvedHash = LegacyTemplateSha256;
                    approvedLineCount = 376;
                    break;
                default:
                    throw InvalidTemplate("Unsupported template version " + version +
                        ". Update the Commandments Companion package before provisioning a newer template.");
            }

            string region = ExtractRegion(document, BeginMarker, EndMarker);
            string header = " version=\"" + version + "\" target=\".gitignore\" sha256=\"" +
                            approvedHash + "\" -->\n```gitignore\n";
            if (!region.StartsWith(header, StringComparison.Ordinal) ||
                !region.EndsWith("```\n", StringComparison.Ordinal))
            {
                throw InvalidTemplate("The payload markers or fenced block are invalid.");
            }

            string payload = region.Substring(header.Length, region.Length - header.Length - 4);
            byte[] bytes = _utf8.GetBytes(payload);
            string hash;
            using (SHA256 sha256 = SHA256.Create())
            {
                hash = BitConverter.ToString(sha256.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
            }

            if (payload.StartsWith("\uFEFF", StringComparison.Ordinal) ||
                !payload.EndsWith("\n", StringComparison.Ordinal) ||
                payload.EndsWith("\n\n", StringComparison.Ordinal) ||
                payload.Count(character => character == '\n') != approvedLineCount || hash != approvedHash)
            {
                throw InvalidTemplate("The payload does not match the approved line count, newlines, or SHA-256.");
            }

            return bytes;
        }

        /// <summary>Reads a bounded regular file from this project's managed documentation as strict UTF-8.</summary>
        /// <param name="projectRoot">Explicit Unity project root.</param>
        /// <param name="relativePath">Path within the managed documentation copy.</param>
        /// <returns>The decoded documentation text.</returns>
        private static string ReadDocumentationFile(string projectRoot, string relativePath)
        {
            string projectRelativePath = CommandmentsIntegration.ManagedContentDirectory + "/" + relativePath;
            ForgeProjectPaths.RequireRegularTarget(projectRoot, projectRelativePath, false);
            string path = ForgeProjectPaths.SafePath(projectRoot, projectRelativePath);
            if (!File.Exists(path))
            {
                throw InvalidTemplate("Missing " + projectRelativePath + ".");
            }

            // Decode explicitly so UTF-16 or invalid UTF-8 cannot be silently accepted by StreamReader.
            return _utf8.GetString(CommandmentsIntegration.ReadLocalBytes(projectRoot, relativePath));
        }

        /// <summary>Removes the optional opening byte-order mark and normalizes Markdown newlines.</summary>
        /// <param name="text">Decoded technique text.</param>
        /// <returns>The normalized Markdown text.</returns>
        private static string Normalize(string text)
        {
            if (text.StartsWith("\uFEFF", StringComparison.Ordinal))
            {
                text = text.Substring(1);
            }

            return NormalizeNewlines(text);
        }

        /// <summary>Converts CRLF and bare CR to LF for parsing the documentation markers.</summary>
        /// <param name="text">Decoded documentation text.</param>
        /// <returns>The text with LF line endings.</returns>
        private static string NormalizeNewlines(string text) => text.Replace("\r\n", "\n").Replace('\r', '\n');

        /// <summary>Finds the only complete, line-delimited template region and excludes both marker tokens.</summary>
        /// <param name="text">Normalized documentation text.</param>
        /// <param name="begin">Exact opening marker prefix.</param>
        /// <param name="end">Exact closing marker.</param>
        /// <returns>The text between the marker tokens.</returns>
        private static string ExtractRegion(string text, string begin, string end)
        {
            int start = text.IndexOf(begin, StringComparison.Ordinal);
            int finish = text.IndexOf(end, StringComparison.Ordinal);
            if (start < 0 || finish < start + begin.Length ||
                (start > 0 && text[start - 1] != '\n') ||
                text[finish - 1] != '\n' ||
                (finish + end.Length < text.Length && text[finish + end.Length] != '\n') ||
                text.IndexOf(begin, start + begin.Length, StringComparison.Ordinal) >= 0 ||
                text.IndexOf(end, finish + end.Length, StringComparison.Ordinal) >= 0)
            {
                throw InvalidTemplate("The documentation must contain one complete, unambiguous marked region.");
            }

            return text.Substring(start + begin.Length, finish - start - begin.Length);
        }

        /// <summary>Creates an actionable error for unusable documentation before any target write.</summary>
        /// <param name="detail">Reason the template cannot be used.</param>
        /// <returns>The error reported by the installer.</returns>
        private static InvalidDataException InvalidTemplate(string detail)
        {
            return new InvalidDataException(detail + " Run Update Geurts Game Forge Commandments and try again. " +
                                            "The project .gitignore has not been changed.");
        }
    }
}

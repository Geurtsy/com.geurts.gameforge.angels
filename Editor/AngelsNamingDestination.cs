// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;

namespace Geurts.GameForge.Angels.Editor
{
    internal static class AngelsNamingDestination
    {
        // Angels allocates the documented optional number; Codex supplies semantic segments only.
        internal static string Allocate(string source, string folder, AngelsCodexName proof, IEnumerable<string> reserved = null)
        {
            var used = new HashSet<string>(reserved ?? Array.Empty<string>(), StringComparer.OrdinalIgnoreCase);
            string extension = Path.GetExtension(source), target = folder + "/" + proof.Name + extension;
            bool Occupied(string path) => used.Contains(path) || !string.Equals(source, path, StringComparison.Ordinal) && (File.Exists(path) || File.Exists(path + ".meta") || Directory.Exists(path) || Directory.Exists(path + ".meta") || !string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(path)));
            string[] segments = proof.Name.Split('_');
            string stem = string.Join("_", segments, 0, 3), original = Path.GetFileNameWithoutExtension(source);
            // Retain an already allocated identity even if another member of its series was removed.
            if (Path.GetDirectoryName(source)?.Replace('\\', '/') == folder &&
                Regex.IsMatch(original, "^" + Regex.Escape(stem) + @"_[0-9]+$") && !used.Contains(source))
            {
                proof.Name = original; return source;
            }
            if (!Occupied(target)) return target;
            // Bound allocation to the largest reviewed current-assets scan; never overwrite on exhaustion.
            for (int number = 1; number <= 16384; number++)
            {
                string name = stem + "_" + number.ToString(CultureInfo.InvariantCulture);
                target = folder + "/" + name + extension;
                if (Occupied(target)) continue;
                proof.Name = name; proof.Reason = "Duplicate name resolved with version " + number + ". " + proof.Reason; if (proof.Reason.Length > 240) proof.Reason = proof.Reason.Substring(0, 240); return target;
            }
            throw new IOException("No free version number within the 16384-name allocation bound; existing files remain protected.");
        }
    }
}

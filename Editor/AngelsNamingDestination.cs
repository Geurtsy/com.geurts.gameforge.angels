// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;

namespace Geurts.GameForge.Angels.Editor
{
    internal static class AngelsNamingDestination
    {
        // The suffix represents the stable asset identity, never a claimed game variant.
        internal static string Allocate(string source, string folder, AngelsCodexName proof, IEnumerable<string> reserved = null)
        {
            var used = new HashSet<string>(reserved ?? Array.Empty<string>(), StringComparer.OrdinalIgnoreCase);
            string extension = Path.GetExtension(source), target = folder + "/" + proof.Name + extension;
            bool Occupied(string path) => used.Contains(path) || !string.Equals(source, path, StringComparison.Ordinal) && (File.Exists(path) || File.Exists(path + ".meta") || Directory.Exists(path) || !string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(path)));
            if (!Occupied(target)) return target;
            string[] segments = proof.Name.Split('_'); string baseDescription = segments[2]; if (baseDescription.Length > 44) baseDescription = baseDescription.Substring(0, 44);
            foreach (int length in new[] { 8, 16, 32 })
            {
                string name = segments[0] + "_" + segments[1] + "_" + baseDescription + "Id" + proof.Guid.Substring(0, length).ToUpperInvariant();
                target = folder + "/" + name + extension;
                if (Occupied(target)) continue;
                proof.Name = name; proof.Reason = "Estimated identity suffix resolves a name collision. " + proof.Reason; if (proof.Reason.Length > 240) proof.Reason = proof.Reason.Substring(0, 240); return target;
            }
            throw new IOException("All stable identity destinations are occupied; existing files remain protected.");
        }
    }
}

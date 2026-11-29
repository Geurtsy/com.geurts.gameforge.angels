// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;

namespace Geurts.GameForge.Angels.Editor
{
    /// <summary>Allocates versioned destinations without replacing assets or reserved targets.</summary>
    internal static class AngelsNamingDestination
    {
        // Angels allocates the documented optional number; Codex supplies semantic segments only.
        /// <summary>Allocates an available target, retaining the version suffix when possible and updating the naming proof.</summary>
        /// <param name="source">The current Unity source path.</param>
        /// <param name="folder">The approved target folder.</param>
        /// <param name="proof">The accepted semantic name and its evidence.</param>
        /// <param name="reserved">Target paths already reserved by the current plan.</param>
        /// <returns>The first admissible target, or an error if the allocation bound is exhausted.</returns>
        internal static string Allocate(string source, string folder, AngelsCodexName proof, IEnumerable<string> reserved = null)
        {
            var used = new HashSet<string>(reserved ?? Array.Empty<string>(), StringComparer.OrdinalIgnoreCase);
            string extension = Path.GetExtension(source);
            bool Occupied(string path) => used.Contains(path) || !string.Equals(source, path, StringComparison.Ordinal) && (File.Exists(path) || File.Exists(path + ".meta") || Directory.Exists(path) || Directory.Exists(path + ".meta") || !string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(path)));
            string[] segments = proof.Name.Split('_');
            string stem = string.Join("_", segments, 0, 3);
            // A recorded allocation takes precedence on retries; otherwise retain the authored
            // final number across semantic changes and folder moves. Never infer it from description digits.
            string version = segments.Length == 4 ? AngelsAssetNames.UnpaddedNumber(segments[3]) : AngelsAssetNames.ExistingVersionNumber(source);
            proof.Name = version == null ? stem : stem + "_" + version;
            string target = folder + "/" + proof.Name + extension;
            if (!Occupied(target)) return target;
            // Bound allocation to the largest reviewed current-assets scan; never overwrite on exhaustion.
            for (int number = 0; number < 16384; number++)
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

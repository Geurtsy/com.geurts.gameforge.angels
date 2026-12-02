// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

using Geurts.GameForge.God.Editor;

namespace Geurts.GameForge.Angels.Editor
{
    /// <summary>Reads the documentation's folder registry without maintaining a second directory template.</summary>
    internal static class ForgeProjectLayout
    {
        internal const string DefinitionPath = "GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureDefinition.json";
        private const string Profile = "full-project-structure";
        private static readonly UTF8Encoding _strictUtf8 = new UTF8Encoding(false, true);


        /// <summary>Carries the owned managed-folder registry and its declared creation profiles.</summary>
        [Serializable] private sealed class Definition
        {
            public string schemaVersion = null;
            public string definitionVersion = null;
            public int managedFolderCount = 0;
            public int projectStructureFolderCount = 0;
            public string[] contentCategories = null;
            public ProfileDefinition[] creationProfiles = null;
            public Folder[] managedFolders = null;
        }

        /// <summary>Declares the owner and expected number of paths for one creation profile.</summary>
        [Serializable] private sealed class ProfileDefinition { public string id = null, owner = null; public int folderCount = 0; }

        /// <summary>Carries one literal path, its parent and its ownership rules.</summary>
        [Serializable] private sealed class Folder
        {
            public string path = null;
            public string requirement = null;
            public string parent = null;
            public string contentCategory = null;
            public Automation automation = null;
        }

        /// <summary>Carries the creation and preservation permissions for a managed path.</summary>
        [Serializable] private sealed class Automation
        {
            public bool mayCreate = false;
            public bool mayRemove = false;
            public string owner = null;
            public string[] creationProfiles = null;
        }

        /// <summary>Reads the matching JSON and Markdown folder authorities and validates the full profile.</summary>
        /// <param name="root">The Unity project containing the selected local Commandments.</param>
        /// <param name="checkFolderConflicts">Whether to reject files occupying selected folder paths.</param>
        /// <returns>The authorized full-profile paths in parent-first order.</returns>
        internal static string[] Read(string root, bool checkFolderConflicts = true)
        {
            string source = SafePath(root, DefinitionPath);
            if (!File.Exists(source))
                throw new InvalidOperationException("Build Forge needs the installed documentation folder template. Use Update Geurts Game Forge Commandments to install the project guidance first.");
            string json = _strictUtf8.GetString(CommandmentsIntegration.ReadLocalBytes(root, "GeurtsTechniques/GeurtsFolderStructureDefinition.json"));
            var definition = JsonUtility.FromJson<Definition>(json);
            string[] folders = Validate(root, definition, checkFolderConflicts);
            string markdown = _strictUtf8.GetString(CommandmentsIntegration.ReadLocalBytes(root, "GeurtsTechniques/GeurtsFolderStructureTechnique.md")).Replace("\r\n", "\n");
            var literal = Regex.Match(markdown, @"(?s)<!-- GEURTS-FOLDER-PATHS:BEGIN -->\s*```text\n(?<paths>.*?)\n```\s*<!-- GEURTS-FOLDER-PATHS:END -->");
            if (!literal.Success || !MatchesLiteralRegistry(definition, literal.Groups["paths"].Value.Split('\n')))
                throw new InvalidOperationException("The folder definition and literal Markdown registry disagree. Repair local Commandments.");
            return folders;
        }

        /// <summary>Requires the literal registry to list each validated path exactly once with matching case.</summary>
        /// <param name="definition">The already validated machine-readable authority.</param>
        /// <param name="paths">The documented literal path lines in their original order.</param>
        /// <returns>Whether both authorities name the same exact path set.</returns>
        private static bool MatchesLiteralRegistry(Definition definition, string[] paths)
        {
            if (paths.Length != definition.managedFolderCount) return false;
            var remaining = new HashSet<string>(definition.managedFolders.Select(folder => folder.path), StringComparer.Ordinal);
            foreach (string path in paths)
                if (!remaining.Remove(path)) return false;
            return remaining.Count == 0;
        }

        /// <summary>Checks whether every authorized folder already exists and reports any missing paths.</summary>
        /// <param name="root">The selected Unity project root.</param>
        /// <param name="folders">Previously validated folder paths.</param>
        /// <param name="detail">The current count-based status.</param>
        /// <returns>Whether all selected directories exist.</returns>
        internal static bool Complete(string root, string[] folders, out string detail)
        {
            int missing = 0;
            foreach (string folder in folders)
            {
                string path = SafePath(root, folder);
                if (File.Exists(path)) throw new InvalidOperationException("A file blocks the required folder: " + folder);
                if (!Directory.Exists(path)) missing++;
            }
            detail = missing == 0 ? "All " + folders.Length + " project folders are present." :
                missing + " of " + folders.Length + " project folders still need to be created.";
            return missing == 0;
        }

        /// <summary>Parses one machine-readable folder definition for the selected project.</summary>
        /// <param name="root">The root used to validate containment and conflicts.</param>
        /// <param name="json">The exact candidate folder definition text.</param>
        /// <param name="checkFolderConflicts">Whether to reject files occupying selected folder paths.</param>
        /// <returns>The authorized full-profile paths in parent-first order.</returns>
        internal static string[] Parse(string root, string json, bool checkFolderConflicts = true) =>
            Validate(root, JsonUtility.FromJson<Definition>(json), checkFolderConflicts);

        /// <summary>Checks the schema, profile owners, path safety, parent hierarchy and required scenes.</summary>
        /// <param name="root">The Unity project containing the managed paths.</param>
        /// <param name="definition">The deserialized definition to validate.</param>
        /// <param name="checkFolderConflicts">Whether to reject files occupying selected folder paths.</param>
        /// <returns>The approved creation paths sorted with parents first.</returns>
        private static string[] Validate(string root, Definition definition, bool checkFolderConflicts)
        {
            if (definition == null || definition.schemaVersion != "1.0.0" ||
                !Version.TryParse(definition.definitionVersion, out var version) || version < new Version(0, 13, 0) ||
                definition.managedFolders == null || definition.managedFolders.Length != definition.managedFolderCount)
                throw new InvalidOperationException("Update Commandments: Angels requires folder definition 0.13.0 or newer (schema 1.0.0).");

            var categories = new[] { "unity-project", "generated-content", "tooling", "documentation", "third-party-content" };
            if (definition.contentCategories == null || !definition.contentCategories.OrderBy(item => item).SequenceEqual(categories.OrderBy(item => item)))
                throw new InvalidOperationException("The folder definition declares unsupported content categories.");
            var owners = new Dictionary<string, string> { { "full-project-structure", "folder-structure-tool" }, { "native-entry", "native-entry-manager" }, { "gdd-scaffolding", "native-entry-manager" }, { "bootstrap", "god-bootstrap" } };
            if (definition.creationProfiles == null || definition.creationProfiles.Length != owners.Count || definition.creationProfiles.Select(item => item?.id).Distinct().Count() != owners.Count ||
                definition.creationProfiles.Any(item => item == null || !owners.TryGetValue(item.id, out string owner) || owner != item.owner))
                throw new InvalidOperationException("The folder definition declares unsupported creation profiles or owners.");
            var profile = definition.creationProfiles.Single(item => item.id == Profile);
            if (profile.folderCount != definition.projectStructureFolderCount) throw new InvalidOperationException("The full profile's declared count is inconsistent.");
            var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var selected = new List<Folder>();
            foreach (var folder in definition.managedFolders)
            {
                if (folder == null) throw new InvalidOperationException("The folder definition contains an empty entry.");
                if (!categories.Contains(folder.contentCategory) || (folder.requirement != "required" && folder.requirement != "optional") || folder.automation == null || folder.automation.mayRemove || folder.automation.creationProfiles == null ||
                    folder.automation.creationProfiles.Distinct().Count() != folder.automation.creationProfiles.Length || folder.automation.creationProfiles.Any(item => !owners.ContainsKey(item)))
                    throw new InvalidOperationException("Malformed category, permission or profile for " + folder.path);
                SafePath(root, folder.path);
                if (!known.Add(folder.path)) throw new InvalidOperationException("Duplicate folder definition: " + folder.path);
                string parent = folder.path.Contains('/') ? folder.path.Substring(0, folder.path.LastIndexOf('/')) : null;
                // Unity's JSON serializer represents a JSON null string as an empty string.
                if (!string.Equals(parent ?? "", folder.parent ?? "", StringComparison.Ordinal))
                    throw new InvalidOperationException("Incorrect parent in folder definition: " + folder.path);
                if (folder.automation?.creationProfiles?.Contains(Profile) != true) continue;
                if (!folder.automation.mayCreate || folder.automation.mayRemove || folder.automation.owner != "folder-structure-tool")
                    throw new InvalidOperationException("Folder creation is not authorized by the definition: " + folder.path);
                selected.Add(folder);
            }
            if (selected.Count == 0 || selected.Count != definition.projectStructureFolderCount)
                throw new InvalidOperationException("The folder definition's project structure count is invalid.");
            foreach (var folder in definition.managedFolders)
                if (!string.IsNullOrEmpty(folder.parent) && !known.Contains(folder.parent)) throw new InvalidOperationException("The registry omits a parent: " + folder.path);
            foreach (var folder in selected)
            {
                if (!string.IsNullOrEmpty(folder.parent) && !selected.Any(item => item.path == folder.parent))
                    throw new InvalidOperationException("The folder profile omits a parent: " + folder.path);
                if (checkFolderConflicts && File.Exists(SafePath(root, folder.path)))
                    throw new InvalidOperationException("A file blocks the required folder: " + folder.path);
            }
            foreach (string sceneFolder in new[] { "Boot", "Frontend", "Gameplay", "Test", "Sandbox" })
                if (!selected.Any(item => item.path == "Assets/_Project/Scenes/" + sceneFolder && item.requirement == "required"))
                    throw new InvalidOperationException("Update Documentation: the required scene folder is missing from its definition: " + sceneFolder);
            return selected.OrderBy(item => item.path.Count(character => character == '/')).ThenBy(item => item.path, StringComparer.Ordinal)
                .Select(item => item.path).ToArray();
        }

        /// <summary>Resolves one folder or authority path using God's project boundary checks.</summary>
        /// <param name="root">The selected Unity project root.</param>
        /// <param name="relative">The project-relative path to resolve.</param>
        /// <returns>The safe absolute path beneath the root.</returns>
        internal static string SafePath(string root, string relative) => ForgeProjectPaths.SafePath(root, relative);
    }
}

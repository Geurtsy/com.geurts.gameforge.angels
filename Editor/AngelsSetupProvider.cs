// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Geurts.GameForge.God.Editor;
using UnityEditor;

namespace Geurts.GameForge.Angels.Editor
{
    /// <summary>Supported Angels inspection/action surface shared by standalone tools and God's compatibility routes.</summary>
    public sealed class AngelsSetupProvider : IForgeSetupProvider, IForgeProjectTools
    {
        public string OwnerPackageId => AngelsOperations.PackageId;
        public int ContractVersion => 1;
        public bool Busy => AngelsOperations.Busy;
        /// <summary>Offers seven independent workflows; GDD and asset selections remain deliberate owner choices.</summary>
        public IEnumerable<ForgeSetupStep> GetSteps()
        {
            yield return Step("angels_folders", "Project folders", 100, 0, () => { bool ready = ForgeProjectLayout.Complete(AngelsOperations.ProjectRoot, ForgeProjectLayout.Read(AngelsOperations.ProjectRoot), out string detail); return Assessment(ready, detail); });
            yield return Step("angels_assets", "Asset organization", 110, 1, () =>
            {
                var state = AngelsAutoSort.InspectPipeline();
                return new ForgeSetupAssessment(state.Paused ? FORGE_SETUP_STATUS.NEEDS_ACTION : FORGE_SETUP_STATUS.UNKNOWN,
                    state.Settings.Enabled || state.Settings.RenameEnabled ? state.Detail : "Automatic new-import sorting and renaming are off. Enable either explicitly or review existing selected assets in Angels.");
            }, new[] { "angels_folders" });
            yield return Step("angels_git", "Inspect project Git", 120, 2, () => new ForgeSetupAssessment(FORGE_SETUP_STATUS.UNKNOWN, "Inspect Git availability and repository ownership in Angels before choosing local initialization."));
            yield return Step("angels_ignore", "Approved Unity ignore rules", 130, 3, () => Assessment(IsGitIgnoreInstalled(AngelsOperations.ProjectRoot), "Existing differing rules are preserved. Open Angels to inspect or install the approved payload."));
            yield return Step("angels_guide", "Codex guide", 140, 4, () => new ForgeSetupAssessment(FORGE_SETUP_STATUS.UNKNOWN, "Choose an existing destination folder in Angels. No guide location is assumed."));
            yield return Step("angels_gdd", "Game design context", 150, 5, () => new ForgeSetupAssessment(FORGE_SETUP_STATUS.UNKNOWN, "Select Markdown sources and an explicit primary in Angels. Game design is optional for bootstrap."));
            yield return Step("angels_fmod_attributes", "FMOD Git attributes", 160, 6, () =>
            {
                if (!FmodApplicable()) return new ForgeSetupAssessment(FORGE_SETUP_STATUS.NOT_APPLICABLE, "No installed FMOD integration or selected FMOD workflow.");
                bool ready = BuildForgeGitAttributes.Complete(AngelsOperations.ProjectRoot, out string detail); return Assessment(ready, detail);
            });
        }
        private ForgeSetupStep Step(string id, string label, int order, int tool, Func<ForgeSetupAssessment> inspect, string[] dependencies = null) =>
            new ForgeSetupStep(id, OwnerPackageId, label, order, true, dependencies, () => Busy ? new ForgeSetupAssessment(FORGE_SETUP_STATUS.IN_PROGRESS, AngelsOperations.LastResult) : inspect(), () => AngelsWindow.OpenTool(tool));
        private static ForgeSetupAssessment Assessment(bool ready, string detail) => new ForgeSetupAssessment(ready ? FORGE_SETUP_STATUS.READY : FORGE_SETUP_STATUS.NEEDS_ACTION, detail);
        internal static bool FmodApplicable() => AngelsWindow.FmodSelected || UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages().Any(item => item.name == "com.geurts.gameforge.fmod") ||
            Directory.Exists(ForgeProjectPaths.SafePath(AngelsOperations.ProjectRoot, "Assets/Plugins/FMOD"));
        public byte[] LoadGitIgnore(string projectRoot) => BuildForgeIntegration.LoadGitIgnore(projectRoot);
        public byte[] LoadCodexGuide(string projectRoot) => BuildForgeIntegration.LoadCodexGuide(projectRoot);
        public bool IsGitIgnoreInstalled(string projectRoot) => BuildForgeIntegration.IsGitIgnoreInstalled(projectRoot);
        public bool IsCodexGuideInstalled(string projectRoot, string target) => BuildForgeIntegration.IsCodexGuideInstalled(projectRoot, target);
        public bool InstallGitIgnore(string projectRoot) { AngelsOperations.RequireProjectRoot(projectRoot); return AngelsOperations.Run(() => GitIgnoreInstaller.InstallWithConfirmation(projectRoot, GitIgnoreInstallConfirmation.Confirm)); }
        public bool InstallCodexGuide(string projectRoot, string target) { AngelsOperations.RequireProjectRoot(projectRoot); return AngelsOperations.Run(() => CodexGuideInstaller.Install(projectRoot, target, CodexGuideConfirmation.Confirm)); }
        /// <summary>Creates only authorized missing folders after full local validation and preview in the owning tool.</summary>
        public string CreateFolders() => AngelsOperations.Run(() => AngelsFolders.Create(AngelsOperations.ProjectRoot));
    }

    internal static class AngelsFolders
    {
        internal static string Create(string root)
        {
            string[] folders = ForgeProjectLayout.Read(root);
            var targets = folders.Select(relative => ForgeProjectPaths.RequireRegularTarget(root, relative, true)).ToArray();
            string[] guidancePaths = { "GeurtsTechniques/GeurtsFolderStructureDefinition.json", "GeurtsTechniques/GeurtsFolderStructureTechnique.md", "GeurtsTechniqueManifest.md", "GeurtsTechniques/GeurtsForgeSetupContract.json" };
            var guidance = guidancePaths.Select(CommandmentsIntegration.ReadLocalBytes).ToArray();
            var createdPaths = new List<string>();
            int created = 0, existing = 0;
            try
            {
                foreach (string relative in folders)
                {
                    if (Enumerable.Range(0, guidancePaths.Length).Any(index => !CommandmentsIntegration.ReadLocalBytes(guidancePaths[index]).SequenceEqual(guidance[index]))) throw new IOException("Folder guidance changed during this action; review the definition again.");
                    string path = ForgeProjectPaths.RequireRegularTarget(root, relative, true);
                    if (Directory.Exists(path)) { existing++; continue; }
                    if (relative.StartsWith("Assets/", StringComparison.Ordinal))
                    {
                        string parent = relative.Substring(0, relative.LastIndexOf('/'));
                        string guid = AssetDatabase.CreateFolder(parent, Path.GetFileName(relative));
                        if (string.IsNullOrEmpty(guid) || AssetDatabase.GUIDToAssetPath(guid) != relative)
                            throw new IOException("Unity did not create the exact approved folder: " + relative + ". Review any created substitute; no deletion was attempted.");
                    }
                    else Directory.CreateDirectory(path);
                    created++; createdPaths.Add(relative);
                }
                AssetDatabase.Refresh();
                return "Created " + created + " authorized folders; " + existing + " already existed under folder definition 0.13.0. No files or obsolete folders changed." + (createdPaths.Count == 0 ? "" : "\nCreated:\n" + string.Join("\n", createdPaths));
            }
            catch (Exception error) { throw new IOException("Folder creation stopped after " + created + " created and " + existing + " existing folders. Earlier creations remain: " + string.Join(", ", createdPaths) + ". " + error.Message, error); }
        }
    }
}

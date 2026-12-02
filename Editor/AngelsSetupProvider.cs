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
        /// <returns>The independent owner contributions and their read-only assessment callbacks.</returns>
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
        /// <summary>Creates the God-hosted read-only contribution and owner-window route for one Angels workflow.</summary>
        /// <param name="id">Stable setup step identifier.</param>
        /// <param name="label">Visible workflow label.</param>
        /// <param name="order">Order among the registered steps.</param>
        /// <param name="tool">The corresponding Angels tool index.</param>
        /// <param name="inspect">The workflow's local status supplier.</param>
        /// <param name="dependencies">Optional prerequisite step identifiers.</param>
        /// <returns>The registered owner contribution.</returns>
        private ForgeSetupStep Step(string id, string label, int order, int tool, Func<ForgeSetupAssessment> inspect, string[] dependencies = null) =>
            new ForgeSetupStep(id, OwnerPackageId, label, order, true, dependencies, () => Busy ? new ForgeSetupAssessment(FORGE_SETUP_STATUS.IN_PROGRESS, AngelsOperations.LastResult) : inspect(), () => AngelsWindow.OpenTool(tool));
        /// <summary>Pairs readiness with the explanation shown by setup hosts.</summary>
        /// <param name="ready">Whether local verification passed.</param>
        /// <param name="detail">The observed requirement or result.</param>
        /// <returns>The current setup assessment.</returns>
        private static ForgeSetupAssessment Assessment(bool ready, string detail) => new ForgeSetupAssessment(ready ? FORGE_SETUP_STATUS.READY : FORGE_SETUP_STATUS.NEEDS_ACTION, detail);
        /// <summary>Checks explicit preference, installed package evidence and the conventional local vendor directory.</summary>
        /// <returns>Whether the FMOD tool currently applies.</returns>
        internal static bool FmodApplicable() => IsFmodApplicable(AngelsWindow.FmodSelected,
            UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages().Select(item => item.name),
            Directory.Exists(ForgeProjectPaths.SafePath(AngelsOperations.ProjectRoot, "Assets/Plugins/FMOD")));
        /// <summary>Combines opt-in and installed evidence for the optional FMOD workflow.</summary>
        /// <param name="explicitlySelected">Whether the user selected the workflow.</param>
        /// <param name="installedPackageIds">Registered package identifiers, when available.</param>
        /// <param name="conventionalVendorPresent">Whether the expected local vendor directory exists.</param>
        /// <returns>Whether FMOD attributes are applicable.</returns>
        internal static bool IsFmodApplicable(bool explicitlySelected, IEnumerable<string> installedPackageIds, bool conventionalVendorPresent) =>
            explicitlySelected || conventionalVendorPresent || (installedPackageIds ?? Array.Empty<string>()).Contains("com.geurts.gameforge.audio.fmod");
        /// <summary>Reads the approved ignore payload from this project’s compatible local Commandments without writing it.</summary>
        /// <param name="projectRoot">The exact active Unity project root; reads never install or update its guidance.</param>
        /// <returns>The approved ignore payload bytes from the selected local documentation.</returns>
        public byte[] LoadGitIgnore(string projectRoot) => BuildForgeIntegration.LoadGitIgnore(projectRoot);
        /// <summary>Renders the approved offline guide for this project without choosing or changing a destination.</summary>
        /// <param name="projectRoot">The exact active Unity project root; reads never install or update its guidance.</param>
        /// <returns>The rendered guide bytes for this project’s documentation entry.</returns>
        public byte[] LoadCodexGuide(string projectRoot) => BuildForgeIntegration.LoadCodexGuide(projectRoot);
        /// <summary>Checks whether the existing ignore target matches the approved payload without repairing differing content.</summary>
        /// <param name="projectRoot">The exact active Unity project root; reads never install or update its guidance.</param>
        /// <returns>Whether the existing target matches the approved payload.</returns>
        public bool IsGitIgnoreInstalled(string projectRoot) => BuildForgeIntegration.IsGitIgnoreInstalled(projectRoot);
        /// <summary>Checks the explicitly selected guide target against the rendered payload without rewriting it.</summary>
        /// <param name="projectRoot">The exact active Unity project root; reads never install or update its guidance.</param>
        /// <param name="target">The exact AGENTS.md destination in an explicitly selected existing folder.</param>
        /// <returns>Whether the explicitly selected existing guide matches the rendered payload.</returns>
        public bool IsCodexGuideInstalled(string projectRoot, string target) => BuildForgeIntegration.IsCodexGuideInstalled(projectRoot, target);
        /// <summary>Offers a separately confirmed create-only ignore installation under the active-project and owner guards.</summary>
        /// <param name="projectRoot">The exact active Unity project root; reads never install or update its guidance.</param>
        /// <returns>Whether the owner installed or verified the approved target; false when confirmation is declined.</returns>
        public bool InstallGitIgnore(string projectRoot) { AngelsOperations.RequireProjectRoot(projectRoot); return AngelsOperations.Run(() => GitIgnoreInstaller.InstallWithConfirmation(projectRoot, GitIgnoreInstallConfirmation.Confirm)); }
        /// <summary>Offers separate cancel-default replacement of the explicitly selected guide in an existing folder.</summary>
        /// <param name="projectRoot">The exact active Unity project root; reads never install or update its guidance.</param>
        /// <param name="target">The exact AGENTS.md destination in an explicitly selected existing folder.</param>
        /// <returns>Whether the selected target was installed or verified; false when confirmation is declined.</returns>
        public bool InstallCodexGuide(string projectRoot, string target) { AngelsOperations.RequireProjectRoot(projectRoot); return AngelsOperations.Run(() => CodexGuideInstaller.Install(projectRoot, target, CodexGuideConfirmation.Confirm)); }
        /// <summary>Creates only missing full-profile folders after the caller completes a fresh confirmed God Commandments Update and waits for verified success for the managed documentation, three Copilot files and portable root route on every run, including reruns. A check, package update or saved automatic consent is insufficient; cancelled, failed or offline Update defers this separate folder action.</summary>
        /// <returns>The actual created/existing folder result after local validation; this action never starts Update.</returns>
        public string CreateFolders() => AngelsOperations.Run(() => AngelsFolders.Create(AngelsOperations.ProjectRoot));
    }

    /// <summary>Creates only authorized missing folders and rechecks the reviewed guidance and each exact target.</summary>
    internal static class AngelsFolders
    {
        /// <summary>Validates the local full profile and creates missing directories in parent-first order.</summary>
        /// <param name="root">The active Unity project with compatible local Commandments.</param>
        /// <returns>The actual created and existing folder counts.</returns>
        internal static string Create(string root)
        {
            string[] folders = ForgeProjectLayout.Read(root);
            var targets = folders.Select(relative => ForgeProjectPaths.RequireRegularTarget(root, relative, true)).ToArray();
            string[] guidancePaths = { "GeurtsTechniques/GeurtsFolderStructureDefinition.json", "GeurtsTechniques/GeurtsFolderStructureTechnique.md", "GeurtsTechniques/GeurtsForgeSetupContract.json" };
            guidancePaths = guidancePaths.Concat(CommandmentsPackageRegistry.Read(root).SourcePaths).Distinct(StringComparer.Ordinal).ToArray();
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

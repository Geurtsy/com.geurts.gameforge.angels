// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Geurts.GameForge.God.Editor;
namespace Geurts.GameForge.Angels.Editor
{
    /// <summary>Supported explicit Editor task APIs. Reads do not apply changes; mutations use the owning lifecycle and foundation gate.</summary>
    public static class AngelsProjectTools
    {
        public const string ApiVersion = "1.1.0";
        private static readonly AngelsSetupProvider _owner = new AngelsSetupProvider();
        /// <summary>Previews the exact full folder profile from the selected project's compatible local guidance.</summary>
        /// <param name="projectRoot">The exact active Unity project root; reads never install or update its guidance.</param>
        /// <returns>The exact authorized full-profile folder paths from the compatible local snapshot.</returns>
        public static string[] PreviewFolders(string projectRoot) => ForgeProjectLayout.Read(projectRoot);
        /// <summary>Creates only missing full-profile folders after the caller completes a fresh confirmed God Commandments Update and waits for verified success for the managed documentation, three Copilot files and portable root route on every run, including reruns. A check, package update or saved automatic consent is insufficient; cancelled, failed or offline Update defers this separate folder action.</summary>
        /// <param name="projectRoot">The exact active Unity project root; reads never install or update its guidance.</param>
        /// <returns>The actual created/existing folder result after local validation; this action never starts Update.</returns>
        public static string CreateFolders(string projectRoot) { AngelsOperations.RequireProjectRoot(projectRoot); return _owner.CreateFolders(); }
        /// <summary>Reads the exact approved ignore payload without changing a target.</summary>
        /// <param name="projectRoot">The exact active Unity project root; reads never install or update its guidance.</param>
        /// <returns>The approved ignore payload bytes; no destination is changed.</returns>
        public static byte[] ReadApprovedGitIgnore(string projectRoot) => _owner.LoadGitIgnore(projectRoot);
        /// <summary>Offers the create-only approved ignore action through its separate owner gate and confirmation.</summary>
        /// <param name="projectRoot">The exact active Unity project root; reads never install or update its guidance.</param>
        /// <returns>Whether the owner installed or verified the approved target; false when confirmation is declined.</returns>
        public static bool InstallGitIgnore(string projectRoot) => _owner.InstallGitIgnore(projectRoot);
        /// <summary>Renders the selected project entry into the approved offline Codex guide payload.</summary>
        /// <param name="projectRoot">The exact active Unity project root; reads never install or update its guidance.</param>
        /// <returns>The rendered guide payload bytes without an installation side effect.</returns>
        public static byte[] RenderCodexGuide(string projectRoot) => _owner.LoadCodexGuide(projectRoot);
        /// <summary>Offers separate cancel-default review for an explicitly selected AGENTS.md in an existing folder.</summary>
        /// <param name="projectRoot">The exact active Unity project root; reads never install or update its guidance.</param>
        /// <param name="target">The exact AGENTS.md destination in an explicitly selected existing folder.</param>
        /// <returns>Whether the selected target was installed or verified; false when confirmation is declined.</returns>
        public static bool InstallCodexGuide(string projectRoot, string target) => _owner.InstallCodexGuide(projectRoot, target);
        /// <summary>Inspects documentation compatibility and portable root routing without creating files.</summary>
        /// <param name="projectRoot">The exact active Unity project root; reads never install or update its guidance.</param>
        /// <returns>The read-only compatibility and portable routing assessment.</returns>
        public static CodexRootGuideStatus InspectCodexRootGuide(string projectRoot) => PortableCodexGuide.Inspect(projectRoot);
        /// <summary>Explicitly installs only the root managed block through the owner's lifecycle and cancel-default review.</summary>
        /// <param name="projectRoot">The exact active Unity project root; reads never install or update its guidance.</param>
        /// <returns>Whether the portable managed block was installed or verified; false on declined confirmation.</returns>
        public static bool InstallCodexRootGuide(string projectRoot)
        {
            AngelsOperations.RequireProjectRoot(projectRoot);
            return AngelsOperations.Run(() => PortableCodexGuide.Install(projectRoot, CodexGuideConfirmation.ConfirmPortable));
        }
        /// <summary>Reads only the selected project's manifest and registered design paths; never discovers unrelated files.</summary>
        /// <param name="projectRoot">The exact active Unity project root; reads never install or update its guidance.</param>
        /// <returns>The explicitly registered design-document paths, without discovery.</returns>
        public static string[] InspectRegisteredGameDesign(string projectRoot) => BuildForgeGameDesign.GetDocumentPaths(projectRoot);
        /// <summary>Reads the selected manifest primary and returns its actionable validation detail.</summary>
        /// <param name="projectRoot">The exact active Unity project root; reads never install or update its guidance.</param>
        /// <param name="path">The resolved project-relative primary document path, when valid.</param>
        /// <param name="detail">The actionable local primary-document inspection result.</param>
        /// <returns>Whether the declared primary resolves successfully, with its path and explanation.</returns>
        public static bool InspectPrimaryGameDesign(string projectRoot, out string path, out string detail) => BuildForgeGameDesign.TryGetPrimary(projectRoot, out path, out detail);
        /// <summary>Imports one to 32 explicit Markdown sources and an explicitly selected primary, with cancel-default overwrite review.</summary>
        /// <param name="projectRoot">The exact active Unity project root; reads never install or update its guidance.</param>
        /// <param name="sources">One to 32 explicitly selected Markdown source files; unrelated design files are excluded.</param>
        /// <param name="primarySource">The explicitly selected primary source, or null to retain the current choice.</param>
        /// <returns>The actual imported project-relative document paths.</returns>
        public static string[] ImportGameDesign(string projectRoot, string[] sources, string primarySource = null)
        {
            AngelsOperations.RequireProjectRoot(projectRoot);
            return AngelsOperations.Run(() => BuildForgeGameDesign.ImportDocuments(projectRoot, sources, primarySource,
                paths => GameDesignOverwriteConfirmation.Confirm(projectRoot, paths)));
        }
        /// <summary>Revalidates an existing registered document and makes it primary without changing its bytes.</summary>
        /// <param name="projectRoot">The exact active Unity project root; reads never install or update its guidance.</param>
        /// <param name="relativePath">The exact registered project-relative document to make primary.</param>
        /// <returns>The retained document paths after the selected primary is revalidated and saved.</returns>
        public static string[] MakePrimaryGameDesign(string projectRoot, string relativePath)
        {
            AngelsOperations.RequireProjectRoot(projectRoot);
            return AngelsOperations.Run(() => { string source = BuildForgeGameDesign.ResolveDocument(projectRoot, relativePath); return BuildForgeGameDesign.ImportDocuments(projectRoot, new[] { source }, source); });
        }
        /// <summary>Appends only approved applicable FMOD lines after review; preserves existing target bytes.</summary>
        /// <param name="projectRoot">The exact active Unity project root; reads never install or update its guidance.</param>
        /// <returns>The actual append/verification or cancellation result, preserving existing target bytes.</returns>
        public static string InstallFmodAttributes(string projectRoot) => InstallFmodAttributesCore(projectRoot, out _);
        /// <summary>Applies the separately reviewed FMOD line-ending rules through their owning installer.</summary>
        /// <param name="projectRoot">The selected active Unity project.</param>
        /// <param name="cancelled">Whether the reviewed action was declined.</param>
        /// <returns>The actual installer outcome detail.</returns>
        private static string InstallFmodAttributesCore(string projectRoot, out bool cancelled)
{
            cancelled = false;
            AngelsOperations.RequireProjectRoot(projectRoot); AngelsOperations.RequireAvailable();
            if (!AngelsSetupProvider.FmodApplicable()) throw new InvalidOperationException("Select FMOD applicability or install its integration before reviewing attributes.");
            byte[] target = BuildForgeGitAttributes.TargetSnapshot(projectRoot);
            string payload = BuildForgeGitAttributes.ApprovedPayload(projectRoot);
            if (!AngelsConfirmation.Confirm("Install FMOD attributes", "Append the approved FMOD rules to " + ForgeProjectPaths.SafePath(projectRoot, ".gitattributes") + ".\n\n" + payload + "\nExisting bytes are retained; no Git-index change is made.")) { cancelled = true; return "FMOD attributes cancelled; no file changed."; }
            return AngelsOperations.Run(() => { if (!AngelsSetupProvider.FmodApplicable()) throw new InvalidOperationException("FMOD applicability changed after review; no attributes were written."); return BuildForgeGitAttributes.InstallReviewed(projectRoot, target, payload); });
        }
        /// <summary>Uses the same required FMOD applicability review and returns cancellation without parsing display text.</summary>
        /// <param name="request">The explicit supported-operation request; owner review and applicability are rechecked.</param>
        /// <returns>The structured owner outcome with explicit cancellation and independent verification.</returns>
        public static ForgeOperationResult InstallFmodAttributesOperation(ForgeOperationRequest request)
        {
            string detail = InstallFmodAttributesCore(AngelsOperations.ProjectRoot, out bool cancelled);
            return new ForgeOperationResult(AngelsOperations.PackageId, request.OperationId, cancelled ? FORGE_OPERATION_STATUS.CANCELLED : FORGE_OPERATION_STATUS.SUCCEEDED,
                detail, new[] { ForgeTarget.File(System.IO.Path.Combine(AngelsOperations.ProjectRoot, ".gitattributes")) }, cancelled ? FORGE_VERIFICATION.NOT_APPLICABLE : FORGE_VERIFICATION.UNKNOWN);
        }

    }
}

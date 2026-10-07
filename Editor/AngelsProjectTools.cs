// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Geurts.GameForge.God.Editor;
namespace Geurts.GameForge.Angels.Editor
{
    /// <summary>Supported explicit Editor task APIs. Reads do not apply changes; mutations use the owning lifecycle and foundation gate.</summary>
    public static class AngelsProjectTools
    {
        public const string ApiVersion = "1.1.0";
        private static readonly AngelsSetupProvider Owner = new AngelsSetupProvider();
        /// <summary>Previews the exact full folder profile from the selected project's compatible local guidance.</summary>
        public static string[] PreviewFolders(string projectRoot) => ForgeProjectLayout.Read(projectRoot);
        /// <summary>Creates only missing authorized folders in the active Unity project. Existing content is preserved.</summary>
        public static string CreateFolders(string projectRoot) { AngelsOperations.RequireProjectRoot(projectRoot); return Owner.CreateFolders(); }
        /// <summary>Reads the exact approved ignore payload without changing a target.</summary>
        public static byte[] ReadApprovedGitIgnore(string projectRoot) => Owner.LoadGitIgnore(projectRoot);
        /// <summary>Offers the create-only approved ignore action through its separate owner gate and confirmation.</summary>
        public static bool InstallGitIgnore(string projectRoot) => Owner.InstallGitIgnore(projectRoot);
        /// <summary>Renders the selected project entry into the approved offline Codex guide payload.</summary>
        public static byte[] RenderCodexGuide(string projectRoot) => Owner.LoadCodexGuide(projectRoot);
        /// <summary>Offers separate cancel-default review for an explicitly selected AGENTS.md in an existing folder.</summary>
        public static bool InstallCodexGuide(string projectRoot, string target) => Owner.InstallCodexGuide(projectRoot, target);
        /// <summary>Inspects documentation compatibility and portable root routing without creating files.</summary>
        public static CodexRootGuideStatus InspectCodexRootGuide(string projectRoot) => PortableCodexGuide.Inspect(projectRoot);
        /// <summary>Explicitly installs only the root managed block through the owner's lifecycle and cancel-default review.</summary>
        public static bool InstallCodexRootGuide(string projectRoot)
        {
            AngelsOperations.RequireProjectRoot(projectRoot);
            return AngelsOperations.Run(() => PortableCodexGuide.Install(projectRoot, CodexGuideConfirmation.ConfirmPortable));
        }
        /// <summary>Reads only the selected project's manifest and registered design paths; never discovers unrelated files.</summary>
        public static string[] InspectRegisteredGameDesign(string projectRoot) => BuildForgeGameDesign.GetDocumentPaths(projectRoot);
        /// <summary>Reads the selected manifest primary and returns its actionable validation detail.</summary>
        public static bool InspectPrimaryGameDesign(string projectRoot, out string path, out string detail) => BuildForgeGameDesign.TryGetPrimary(projectRoot, out path, out detail);
        /// <summary>Imports one to 32 explicit Markdown sources and an explicitly selected primary, with cancel-default overwrite review.</summary>
        public static string[] ImportGameDesign(string projectRoot, string[] sources, string primarySource = null)
        {
            AngelsOperations.RequireProjectRoot(projectRoot);
            return AngelsOperations.Run(() => BuildForgeGameDesign.ImportDocuments(projectRoot, sources, primarySource,
                paths => GameDesignOverwriteConfirmation.Confirm(projectRoot, paths)));
        }
        /// <summary>Revalidates an existing registered document and makes it primary without changing its bytes.</summary>
        public static string[] MakePrimaryGameDesign(string projectRoot, string relativePath)
        {
            AngelsOperations.RequireProjectRoot(projectRoot);
            return AngelsOperations.Run(() => { string source = BuildForgeGameDesign.ResolveDocument(projectRoot, relativePath); return BuildForgeGameDesign.ImportDocuments(projectRoot, new[] { source }, source); });
        }
        /// <summary>Appends only approved applicable FMOD lines after review; preserves existing target bytes.</summary>
        public static string InstallFmodAttributes(string projectRoot) => InstallFmodAttributesCore(projectRoot, out _);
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
        public static ForgeOperationResult InstallFmodAttributesOperation(ForgeOperationRequest request)
        {
            string detail = InstallFmodAttributesCore(AngelsOperations.ProjectRoot, out bool cancelled);
            return new ForgeOperationResult(AngelsOperations.PackageId, request.OperationId, cancelled ? FORGE_OPERATION_STATUS.CANCELLED : FORGE_OPERATION_STATUS.SUCCEEDED,
                detail, new[] { ForgeTarget.File(System.IO.Path.Combine(AngelsOperations.ProjectRoot, ".gitattributes")) }, cancelled ? FORGE_VERIFICATION.NOT_APPLICABLE : FORGE_VERIFICATION.UNKNOWN);
        }

    }
}

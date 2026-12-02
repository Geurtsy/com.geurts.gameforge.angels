// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Geurts.GameForge.God.Editor;
using UnityEditor;
using Object = UnityEngine.Object;

namespace Geurts.GameForge.Angels.Editor
{
    /// <summary>Structured explicit project tools; the existing owner gates, previews and confirmations remain authoritative.</summary>
    public sealed class AngelsAutomationProvider : ForgeAutomationProvider
    {
        public override string OwnerPackageId => AngelsOperations.PackageId;
        /// <summary>Inspects root routing only; game-design files and local Git processes require separate explicit requests.</summary>
        /// <param name="targets">Caller-supplied IEnumerable&lt;Object&gt; input selecting the targets for this operation.</param>
        /// <returns>The IEnumerable&lt;ForgeAuthoringObjectResult&gt; result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public override IEnumerable<ForgeAuthoringObjectResult> Inspect(IEnumerable<Object> targets)
        {
            if (targets != null) yield break;
            var status = AngelsProjectTools.InspectCodexRootGuide(AngelsOperations.ProjectRoot);
            yield return new ForgeAuthoringObjectResult("Portable Codex root routing", status.DocumentationReady ? FORGE_AUTHORING_STATE.CHECKED : FORGE_AUTHORING_STATE.UNAVAILABLE,
                status.RoutingState == "ready" ? null : new[] { ForgeAuthoringFinding.Detailed("AI routing", "AGENTS.md", status.Detail,
                    ruleId: "portable_root_routing", ownerPackageId: OwnerPackageId, target: ForgeTarget.File(status.Target), remedy: "Review the separate explicit Angels portable root guide action after resolving any reported conflict.") }, status.Detail, ForgeTarget.File(status.Target), OwnerPackageId);
        }
        /// <summary>Publishes the bounded Angels operations and their supported inspection and execution routes.</summary>
        /// <returns>The operation definitions owned by this brick.</returns>
        protected override IEnumerable<ForgeOperation> Actions()
        {
            yield return new ForgeOperation("create_folders", "Create only missing approved folders in the active project.",
                r => ForgeAutomationUtility.Available(r, string.Join("\n", AngelsProjectTools.PreviewFolders(AngelsOperations.ProjectRoot))),
                r => new ForgeOperationResult(OwnerPackageId, r.OperationId, FORGE_OPERATION_STATUS.SUCCEEDED, AngelsProjectTools.CreateFolders(AngelsOperations.ProjectRoot), AngelsProjectTools.PreviewFolders(AngelsOperations.ProjectRoot).Where(Directory.Exists).Select(ForgeTarget.File)));
            yield return new ForgeOperation("install_root_guide", "Install the portable root managed block while preserving user instructions.",
                r => { var state = AngelsProjectTools.InspectCodexRootGuide(AngelsOperations.ProjectRoot); return ForgeOperationResult.For(r, state.DocumentationReady && state.RoutingState != "conflict" ? FORGE_OPERATION_STATUS.SUCCEEDED : FORGE_OPERATION_STATUS.BLOCKED, state.Detail, FORGE_VERIFICATION.NOT_APPLICABLE); },
                r => FileAction(r, Path.Combine(AngelsOperations.ProjectRoot, "AGENTS.md"), () => AngelsProjectTools.InstallCodexRootGuide(AngelsOperations.ProjectRoot), () => AngelsProjectTools.InspectCodexRootGuide(AngelsOperations.ProjectRoot).RoutingState == "ready"), true);
            yield return new ForgeOperation("install_selected_guide", "Legacy selected-folder whole-guide replacement with its existing overwrite warning.",
                r => { CodexGuideInstaller.ValidateDestination(AngelsOperations.ProjectRoot, r.Argument("target")); return ForgeAutomationUtility.Available(r, "Explicit legacy overwrite destination: " + r.Argument("target")); },
                r => FileAction(r, r.Argument("target"), () => AngelsProjectTools.InstallCodexGuide(AngelsOperations.ProjectRoot, r.Argument("target")), () => BuildForgeIntegration.IsCodexGuideInstalled(AngelsOperations.ProjectRoot, r.Argument("target"))), true);
            yield return new ForgeOperation("install_git_ignore", "Create only a missing approved .gitignore; preserve differing user content.",
                r => ForgeAutomationUtility.Available(r, "Approved payload: " + AngelsProjectTools.ReadApprovedGitIgnore(AngelsOperations.ProjectRoot).Length + " bytes."),
                r => { var owner = new AngelsSetupProvider(); string path = Path.Combine(AngelsOperations.ProjectRoot, ".gitignore"); if (File.Exists(path) && !owner.IsGitIgnoreInstalled(AngelsOperations.ProjectRoot)) return ForgeOperationResult.For(r, FORGE_OPERATION_STATUS.BLOCKED, "Existing differing .gitignore preserved; reconcile it manually."); return FileAction(r, path, () => AngelsProjectTools.InstallGitIgnore(AngelsOperations.ProjectRoot), () => owner.IsGitIgnoreInstalled(AngelsOperations.ProjectRoot)); }, true);
            yield return new ForgeOperation("install_fmod_attributes", "Append only reviewed applicable FMOD attributes through Angels.",
                r => ForgeOperationResult.For(r, AngelsSetupProvider.FmodApplicable() ? FORGE_OPERATION_STATUS.SUCCEEDED : FORGE_OPERATION_STATUS.BLOCKED, "FMOD applicability must be explicitly selected or observed before review.", FORGE_VERIFICATION.NOT_APPLICABLE),
                r => AngelsProjectTools.InstallFmodAttributesOperation(r), true);
            yield return new ForgeOperation("move_assets", "Apply an explicit AngelsAssetMove preview with per-row path review and GUID preservation.",
                r => { var rows = r.RequirePayload<List<AngelsAssetMove>>(); return ForgeAutomationUtility.Available(r, string.Join("\n", rows.Select(row => row.Source + " -> " + row.Destination))); }, ApplyMoves, true);
            yield return new ForgeOperation("configure_auto_sort", "Explicitly enable a reviewed new-import policy or turn it off; existing assets stay in place.",
                r => { var input = r.RequirePayload<AngelsAutoSortRequest>(); if (input.Enabled) AngelsAutoSort.ValidateScope(input.SourceFolder); return ForgeAutomationUtility.Available(r, input.Enabled ? "Review automatic imports from " + input.SourceFolder : "Disable automatic sorting and drop pending work."); },
                r =>
                {
                    var input = r.RequirePayload<AngelsAutoSortRequest>();
                    bool saved = true;
                    if (input.Enabled) saved = AngelsAutoSort.Enable(input.SourceFolder, input.IncludeSubfolders, input.FirstPartyConfirmed, input.PathReferencesReviewed);
                    else AngelsAutoSort.Disable();
                    return ForgeOperationResult.For(r, saved ? FORGE_OPERATION_STATUS.SUCCEEDED : FORGE_OPERATION_STATUS.CANCELLED,
                        saved ? AngelsAutoSort.Inspect().Detail : "Automatic sorting review cancelled; saved policy unchanged.", saved ? FORGE_VERIFICATION.VERIFIED : FORGE_VERIFICATION.NOT_APPLICABLE);
                }, true);
            yield return new ForgeOperation("configure_auto_rename", "Review naming category and semantic purposes for future imports, or disable naming.",
                r => { var input = r.RequirePayload<AngelsAutoRenameRequest>(); if (input.Enabled) { AngelsAutoSort.ValidateScope(input.SourceFolder); (input.Rules ?? throw new ArgumentNullException(nameof(input.Rules))).Validate(); } return ForgeAutomationUtility.Available(r, input.Enabled ? "Review automatic naming from " + input.SourceFolder : "Disable automatic naming and drop queued work."); },
                r =>
                {
                    var input = r.RequirePayload<AngelsAutoRenameRequest>(); bool saved = true;
                    if (input.Enabled) saved = AngelsAutoRename.Enable(input.SourceFolder, input.IncludeSubfolders, input.Rules, input.FirstPartyConfirmed, input.NameAndPathReferencesReviewed);
                    else AngelsAutoRename.Disable();
                    return ForgeOperationResult.For(r, saved ? FORGE_OPERATION_STATUS.SUCCEEDED : FORGE_OPERATION_STATUS.CANCELLED,
                        saved ? AngelsAutoRename.Inspect().Detail : "Automatic naming review cancelled; saved policy unchanged.", saved ? FORGE_VERIFICATION.VERIFIED : FORGE_VERIFICATION.NOT_APPLICABLE);
                }, true);
            yield return new ForgeOperation("test_codex_connection", "Review one synthetic Codex request using the existing sign-in; sends no assets and does not enable naming.",
                r => { AngelsCodexNaming.ValidateExecutable(r.Argument("executable")); return ForgeAutomationUtility.Available(r, "Await execution for a reviewed synthetic Codex request; account usage applies."); },
                async r =>
                {
                    var result = await AngelsCodexNaming.CheckConnectionAsync(r.Argument("executable"));
                    return ForgeOperationResult.For(r, result.Cancelled ? FORGE_OPERATION_STATUS.CANCELLED : result.Connected ? FORGE_OPERATION_STATUS.SUCCEEDED : FORGE_OPERATION_STATUS.FAILED,
                        result.Detail, result.Connected ? FORGE_VERIFICATION.VERIFIED : FORGE_VERIFICATION.NOT_APPLICABLE);
                }, true, mutatesProject: false);
            yield return new ForgeOperation("import_game_design", "Import only explicit Markdown sources with the owner's overwrite review.",
                r => { var input = r.RequirePayload<AngelsAutomationDesignImport>(); return ForgeAutomationUtility.Available(r, string.Join("\n", input.Sources ?? Array.Empty<string>())); },
                r => { var input = r.RequirePayload<AngelsAutomationDesignImport>(); var paths = AngelsProjectTools.ImportGameDesign(AngelsOperations.ProjectRoot, input.Sources, input.PrimarySource); return new ForgeOperationResult(OwnerPackageId, r.OperationId, paths == null || paths.Length == 0 ? FORGE_OPERATION_STATUS.CANCELLED : FORGE_OPERATION_STATUS.SUCCEEDED, paths == null || paths.Length == 0 ? "Import cancelled or no sources accepted; inspect the owner detail before retrying." : "Explicit import completed.", (paths ?? Array.Empty<string>()).Select(path => ForgeTarget.File(Path.Combine(AngelsOperations.ProjectRoot, path))), FORGE_VERIFICATION.UNKNOWN); }, true);
            yield return new ForgeOperation("inspect_git", "Read local Git classification asynchronously without changing metadata.",
                r => ForgeAutomationUtility.Available(r, "Await ExecuteAsync to perform this read-only local process query."),
                async r => { var state = await AngelsGit.InspectAsync(AngelsOperations.ProjectRoot); return ForgeOperationResult.For(r, state.ExecutableAvailable ? FORGE_OPERATION_STATUS.SUCCEEDED : FORGE_OPERATION_STATUS.UNAVAILABLE, state.Detail, state.ExecutableAvailable ? FORGE_VERIFICATION.VERIFIED : FORGE_VERIFICATION.UNKNOWN); }, mutatesProject: false);
            yield return new ForgeOperation("make_primary_game_design", "Select one explicitly registered design document as primary without changing its bytes.",
                r => ForgeAutomationUtility.Available(r, "Explicit registered path: " + r.Argument("path")),
                r => { var paths = AngelsProjectTools.MakePrimaryGameDesign(AngelsOperations.ProjectRoot, r.Argument("path")); return new ForgeOperationResult(OwnerPackageId, r.OperationId, FORGE_OPERATION_STATUS.SUCCEEDED, "Selected primary updated through the owner manifest service.", paths.Select(path => ForgeTarget.File(Path.Combine(AngelsOperations.ProjectRoot, path)))); });
            yield return new ForgeOperation("initialize_git", "Initialize only this active project after explicit owner review; enclosing repositories are preserved.",
                r => ForgeAutomationUtility.Available(r, "Await execution for Git classification and cancel-default owner review. Initial branch: " + r.Argument("initial_branch", "main")), AngelsGit.InitializeOperationAsync, true);
        }
        /// <summary>Applies an explicitly reviewed file operation and verifies the exact result before reporting success.</summary>
        /// <param name="request">The explicit owner request.</param>
        /// <param name="target">The owned file to verify.</param>
        /// <param name="action">The confirmed owner action.</param>
        /// <param name="verify">The read-only result check.</param>
        /// <returns>The actual operation and verification outcome.</returns>
        private static ForgeOperationResult FileAction(ForgeOperationRequest request, string target, Func<bool> action, Func<bool> verify)
        {
            bool accepted = action(); bool checkedState = accepted && verify();
            return new ForgeOperationResult(request.OwnerPackageId, request.OperationId, !accepted ? FORGE_OPERATION_STATUS.CANCELLED : checkedState ? FORGE_OPERATION_STATUS.SUCCEEDED : FORGE_OPERATION_STATUS.FAILED,
                !accepted ? "Owner review cancelled; no replacement was requested." : checkedState ? "Owner operation and resulting bytes verified." : "Result verification failed; inspect the target before retrying.", new[] { ForgeTarget.File(target) }, checkedState ? FORGE_VERIFICATION.VERIFIED : FORGE_VERIFICATION.UNKNOWN);
        }
        /// <summary>Executes a reviewed set of moves and reports the actual GUID-resolved destinations after completion or failure.</summary>
        /// <param name="request">The original typed review rows owned by Angels.</param>
        /// <returns>The verified, partial, cancelled or failed move outcome.</returns>
        private static ForgeOperationResult ApplyMoves(ForgeOperationRequest request)
        {
            var rows = request.RequirePayload<List<AngelsAssetMove>>().Where(row => row != null && row.Selected && !string.IsNullOrEmpty(row.Destination)).ToArray();
            var before = rows.Select(row => new { Row = row, Path = AssetDatabase.GUIDToAssetPath(row.Guid) }).ToArray();
            string detail; bool failed = false;
            try { detail = AngelsAssetMoves.Apply(rows); }
            catch (Exception error) { detail = error.GetBaseException().Message; failed = true; }
            var actual = rows.Where(row => row != null).Select(row => new { Row = row, Path = AssetDatabase.GUIDToAssetPath(row.Guid) }).ToArray();
            int changed = actual.Count(value => value.Path != before.First(item => ReferenceEquals(item.Row, value.Row)).Path);
            bool complete = actual.Length > 0 && actual.All(value => value.Path == value.Row.Destination && AssetDatabase.AssetPathToGUID(value.Path) == value.Row.Guid);
            return new ForgeOperationResult(request.OwnerPackageId, request.OperationId, complete && !failed ? FORGE_OPERATION_STATUS.SUCCEEDED : changed > 0 ? FORGE_OPERATION_STATUS.PARTIAL : failed ? FORGE_OPERATION_STATUS.FAILED : FORGE_OPERATION_STATUS.CANCELLED,
                detail, actual.Select(value => ForgeTarget.File(value.Path)), complete ? FORGE_VERIFICATION.VERIFIED : FORGE_VERIFICATION.UNKNOWN);
        }
    }
    /// <summary>Explicit import queue; inspecting this payload never reads or discovers design document content.</summary>
    public sealed class AngelsAutomationDesignImport { public string[] Sources; public string PrimarySource; }
    /// <summary>Explicit saved import-policy request; enabling requires both acknowledgements and the owner's cancel-default confirmation.</summary>
    public sealed class AngelsAutoSortRequest
    {
        public bool Enabled, FirstPartyConfirmed, PathReferencesReviewed;
        public string SourceFolder = "Assets/_Project";
        public bool IncludeSubfolders = true;
    }
    /// <summary>Explicit future-import naming request; execution retains the owner's category, lookup and cancel-default scope review.</summary>
    public sealed class AngelsAutoRenameRequest
    {
        public bool Enabled, FirstPartyConfirmed, NameAndPathReferencesReviewed;
        public string SourceFolder = "Assets/_Project";
        public bool IncludeSubfolders = true;
        public AngelsRenameRules Rules = new AngelsRenameRules();
    }

}

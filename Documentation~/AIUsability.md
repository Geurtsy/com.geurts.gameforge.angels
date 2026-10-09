# AI usability in Geurts Game Forge Angels

Release 0.6.0. `ForgeCapabilities.json` is this release's machine-readable declaration. Read installed package metadata and discovered owner providers separately; declaration alone never proves readiness. Planned features remain unavailable. Consumers update manually from Git.

Use `ForgeOperations.Discover(packageId)` for supported operations, `Inspect(request)` for read-only admission, and `Execute(request)` or awaited `ExecuteAsync(request)` for an explicitly requested action. Existing owner APIs remain supported. Mutations retain owner lifecycle/preflight and required confirmation; draft payloads are explicit owner types. Outcomes distinguish success, cancellation, failure, partial completion, blocked and unavailable. Verification is separate.

`ForgeProjectReport.Capture()` in God reads owned assets and loaded scenes. Pass an explicit target collection to restrict scope. It never opens other scenes, runs deep checks, repairs assets or reads game-design files. Object/property identity remains unknown when it cannot be resolved. Metadata/owner-running observations do not certify runtime behavior.

## Supported operations

- `inspect_sources`: Read-only supported owner source rules. No deep/runtime checks.
- `create_folders`: Create only missing approved folders in the active project.
- `install_root_guide`: Install the portable root managed block while preserving user instructions.
- `install_selected_guide`: Legacy selected-folder whole-guide replacement with its existing overwrite warning.
- `install_git_ignore`: Create only a missing approved .gitignore; preserve differing user content.
- `install_fmod_attributes`: Append only reviewed applicable FMOD attributes through Angels.
- `test_codex_connection`: Reviewed asynchronous synthetic request through the existing sign-in; no asset or naming policy changes.
- `configure_auto_rename`: Save a reviewed future-import naming category and semantic choices, or disable naming.
- `configure_auto_sort`: Save a reviewed first-party new-import policy, or disable it and drop pending work.
- `move_assets`: Apply an explicit AngelsAssetMove preview with per-row path review and GUID preservation.
- `import_game_design`: Import only explicit Markdown sources with the owner's overwrite review.
- `make_primary_game_design`: Make one explicit imported design primary through the existing reviewed owner service.
- `inspect_git`: Read local Git classification asynchronously without changing metadata.
- `initialize_git`: Initialize only this active project after explicit owner review; enclosing repositories are preserved.

## Operation inputs

Omit `targets` for an owner-wide source inspection. An explicitly empty collection checks no objects. `Inspect` reports admission or source findings; only a separate execution request may change state. Every argument is a string in the request dictionary. Typed payloads remain caller-owned. An inspection result with findings is not a clean-health claim.

| Operation | Explicit input | Dispatch |
|---|---|---|
| `create_folders` | No inputs. Active project; creates only missing approved folders. | Execute |
| `install_root_guide` | No inputs. Exact active project-root AGENTS.md managed block. | Execute; explicit confirmation |
| `install_selected_guide` | Argument `target`: exact selected AGENTS.md file path. | Execute; explicit overwrite confirmation |
| `install_git_ignore` | No inputs. Active project-root .gitignore. | Execute; explicit confirmation |
| `install_fmod_attributes` | No inputs. Owner rechecks FMOD applicability and current .gitattributes. | Execute; explicit confirmation |
| `test_codex_connection` | Argument `executable`: installed regular Windows Codex executable. | ExecuteAsync; explicit usage confirmation |
| `configure_auto_rename` | Payload: `AngelsAutoRenameRequest` with Enabled, SourceFolder, IncludeSubfolders, Rules, FirstPartyConfirmed and NameAndPathReferencesReviewed. | Execute; enabling has cancel-default review |
| `configure_auto_sort` | Payload: `AngelsAutoSortRequest` with Enabled, exact SourceFolder, IncludeSubfolders, FirstPartyConfirmed and PathReferencesReviewed. | Execute; enabling has cancel-default review |
| `move_assets` | Payload: `List<AngelsAssetMove>` from the owner preview; retain Source, Destination and Guid. | Execute; per-row review |
| `import_game_design` | Payload: `AngelsAutomationDesignImport` with explicit `Sources` and `PrimarySource`. | Execute; owner overwrite review |
| `make_primary_game_design` | Argument `path`: an explicitly registered project-relative design document. | Execute |
| `inspect_git` | No inputs. Reads only the active project Git classification. Inspect itself performs no process query. | ExecuteAsync; read-only |
| `initialize_git` | Argument `initial_branch`, default `main`. Active project; existing/enclosing Git ownership is rechecked. | ExecuteAsync; explicit confirmation |

The [owner adapter](../Editor/AngelsAutomationProvider.cs) defines the supported payload types and delegates to the existing owner services. Check `Status`, `Verification`, `Findings` and actual `Targets`; unknown verification never implies rollback. Read-only project reports do not execute any of these actions.

## Automatic import policy

See [the local Help and setup workflow](../README.md#automatic-asset-sorting). Automatic organization requires Commandments 0.48.0 / Forge Setup technique 1.1.0. `AngelsAutoSort.Inspect()` reads configuration and outcomes without scanning. `Enable(sourceFolder, includeSubfolders, firstPartyConfirmed, pathReferencesReviewed)` baselines existing identities only after explicit review; `Disable()` drops pending work and needs no local guidance. New imports share `AngelsAssetMoves` validation and GUID-preserving moves. Cached history is Editor-only; its loss pauses rather than sorting existing reimports. Saved policy changes or guidance/source drift require a new review. No background source discovery or per-frame scan occurs.

`AngelsAutoRename.Inspect()` returns detached naming settings/status without scanning. `PreviewName(path, rules)` computes a supported name without mutation. `Enable(sourceFolder, includeSubfolders, rules, firstPartyConfirmed, nameAndPathReferencesReviewed)` copies `AngelsRenameRules` and retains owner confirmation. `Disable()` narrows the saved policy. Rules require a concrete CapitalCamelCase Category; Images and Audio default to SKIP until semantic purpose is chosen. Compliant names remain. Prefabs and ambiguous/unsupported kinds are excluded. Renaming requires Commandments 0.49.0 / Forge Setup technique 1.2.0. Both options share scope and history; either enablement records a new baseline, and both changes use one guarded Unity move. Changing either policy invalidates previous consent. No automatic existing-content migration is provided.

## Codex connection and rules

`AngelsRenameRules.Source` defaults to `FILENAME`. Set `CODEX`, an explicit `CodexExecutable` and optional bounded `CodexContext` to select the reviewed background visual workflow. This uses the same `configure_auto_rename` operation and automatic import pipeline. `PreviewName` never dispatches an AI request: filename mode formats locally; Codex mode preserves compliant names and rejects other names that need asynchronous visual evidence. See [Codex setup, data, usage, supported types and failure behavior](../README.md#codex-assisted-automatic-naming).

`AngelsCodexNaming.FindExecutable()` reads installed Windows paths only. Await `CheckConnectionAsync(executable, cancellation)` for a separately confirmed synthetic request, or await `test_codex_connection` with string argument `executable`. `AngelsCodexConnectionResult` has Connected, Cancelled and Detail. Neither inspection nor connection checking enables naming or queries existing assets. No runtime AI, peer dependency, credential storage or automatic CLI installation is added.

`AngelsCodexNaming.InspectProjectContext()` reads the local entry/manifest-selected naming owners and the declared primary GDD, returning `AngelsCodexContextStatus` (Ready, CommandmentsVersion, PrimaryDocument, DocumentCount, Utf8Bytes, Detail). It sends no request, scans no assets/supporting GDDs and changes no files. Codex enablement requires Commandments 0.53.0 / Forge Setup 1.5.0 and a valid primary; it reviews exact shared documents and fingerprints them. Readable optional notes may be empty. Earlier Codex history pauses for fresh review; filename-mode history remains compatible. Document drift after review or inference rejects pending names.

## Compile-checked example

The source below is copied into the isolated Unity Editor fixture and compiled before release.

<!-- GEURTS-EXAMPLE: Tools~/Examples/AutomationExample.cs -->
```csharp
// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using Geurts.GameForge.God.Editor;
using Geurts.GameForge.Angels.Editor;
using UnityEngine;

/// <summary>Supported source inspection and explicit automatic import configuration examples. Call deliberately from Editor code.</summary>
public static class GeurtsGameForgeAngelsAutomationExample
{
    /// <summary>Returns exact owner source findings for one explicit object, without executing mutations.</summary>
    public static ForgeOperationResult Inspect(Object selected)
    {
        var request = new ForgeOperationRequest("com.geurts.gameforge.angels", "inspect_sources", new[] { selected });
        return ForgeOperations.Inspect(request);
    }
    /// <summary>Reads the saved import policy and recent outcomes without scanning or moving assets.</summary>
    /// <returns>The current import-owner snapshot.</returns>
    public static AngelsAutoSortStatus InspectAutoSort() => AngelsAutoSort.Inspect();

    /// <summary>Requests a saved import policy. Enabling retains the owner's ownership/path acknowledgements and cancel-default review.</summary>
    /// <param name="policy">Explicit source scope and acknowledgements, or Enabled=false to turn off sorting.</param>
    /// <returns>The owner's actual configuration result; this does not claim that any asset has been sorted.</returns>
    public static ForgeOperationResult ConfigureAutoSort(AngelsAutoSortRequest policy) => ForgeOperations.Execute(
        new ForgeOperationRequest("com.geurts.gameforge.angels", "configure_auto_sort", payload: policy));

    /// <summary>Requests naming of future imports with explicit category, semantic choices and owner review.</summary>
    /// <param name="policy">Naming scope and acknowledgements, or Enabled=false to disable naming.</param>
    /// <returns>The actual owner configuration result; existing assets are not renamed by enablement.</returns>
    public static ForgeOperationResult ConfigureAutoRename(AngelsAutoRenameRequest policy) => ForgeOperations.Execute(
        new ForgeOperationRequest("com.geurts.gameforge.angels", "configure_auto_rename", payload: policy));

    /// <summary>Inspects local naming documentation and the primary GDD without sending an account request.</summary>
    /// <returns>Actual project-context readiness, exact primary and bounded size.</returns>
    public static AngelsCodexContextStatus InspectNamingContext() => AngelsCodexNaming.InspectProjectContext();

    /// <summary>Reviews a synthetic Codex account request without enabling naming or sending project assets.</summary>
    /// <param name="executable">Explicit installed, signed-in Codex executable path.</param>
    /// <returns>The actual asynchronous owner result with separate verification.</returns>
    public static System.Threading.Tasks.Task<ForgeOperationResult> TestCodexConnection(string executable) => ForgeOperations.ExecuteAsync(
        new ForgeOperationRequest("com.geurts.gameforge.angels", "test_codex_connection", arguments: new System.Collections.Generic.Dictionary<string, string> { { "executable", executable } }));

}
```

## Release validation

Run `Tools~/Validate-Release.ps1 -RequireUnityEvidence` before publication. The check rejects stale identity/version/dependencies, unsupported operation claims, unclassified documentation, broken local links and source fingerprints that do not match Unity evidence. `ReleaseDocumentation.json` identifies current guides and historical records. See `AIUsabilityValidation.json` for actual results and limits; a plan is not validation evidence.

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.angels",
  "packageVersion": "0.6.0",
  "dependencies": {
    "com.geurts.gameforge.god": "0.35.0"
  }
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->

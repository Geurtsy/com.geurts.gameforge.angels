# AI usability in Geurts Game Forge Angels

Release 0.12.14. `ForgeCapabilities.json` is this release's machine-readable declaration. Read installed package metadata and discovered owner providers separately; declaration alone never proves readiness. Planned features remain unavailable. Consumers update manually from Git.

Use `ForgeOperations.Discover(packageId)` for supported operations, `Inspect(request)` for read-only admission, and `Execute(request)` or awaited `ExecuteAsync(request)` for an explicitly requested action. Existing owner APIs remain supported. Mutations retain owner lifecycle/preflight and required confirmation; draft payloads are explicit owner types. Outcomes distinguish success, cancellation, failure, partial completion, blocked and unavailable. Verification is separate.

`ForgeProjectReport.Capture()` in God reads owned assets and loaded scenes. Pass an explicit target collection to restrict scope. It never opens other scenes, runs deep checks, repairs assets or reads game-design files. Object/property identity remains unknown when it cannot be resolved. Metadata/owner-running observations do not certify runtime behavior.

## Read only for the task

After the current Commandments entry and manifest, select the row matching the task. Follow additional links only when that work needs them. Release evidence and history are optional during game integration.

| Task | Minimum package reading |
|---|---|
| Configure naming, sorting and exclusions | [Read this section](../README.md#automatic-asset-organization-and-codex-naming) |
| Run a reviewed asset operation | [Read this section](GameIntegration.md) |
| Opt into paid audio analysis | [Read this section](../README.md#actual-audio-analysis-optional) |
| Validate this owner (maintainers) | [Release gate](../Tools~/Validate-Release.ps1) and [recorded evidence](AIUsabilityValidation.json) |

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
| `create_folders` | No inputs. Before each run, complete a fresh confirmed God Commandments Update and wait for verified success for the managed documentation, three Copilot files and portable root route; then execute this separate create-only action. Cancellation, failure or offline Update defers setup. | Execute |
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

Folder validation reuses the parsed JSON definition and requires an exact case-sensitive match to the literal Markdown registry. See [folder registry qualification](Validation/FolderRegistryReads.json).

The [owner adapter](../Editor/AngelsAutomationProvider.cs) defines the supported payload types and delegates to the existing owner services. Check `Status`, `Verification`, `Findings` and actual `Targets`; unknown verification never implies rollback. Read-only project reports do not execute any of these actions.

## Automatic import policy and Codex setup

See [the setup-first workflow, data sharing and safeguards](../README.md#automatic-asset-organization-and-codex-naming). Commandments 0.59.0 / Forge Setup 1.8.2 are required. `AngelsAutoSort.EnableOrganization(sourceFolder, includeSubfolders, rules, firstPartyConfirmed, referencesReviewed)` reviews and saves both sorting and CODEX naming atomically. `AngelsAutoSort.Enable` and `AngelsAutoRename.Enable` remain supported for separate options, sharing one baseline, scope and guarded move. Disable drops queued work; no catch-up scan occurs. New imports and incoming user moves (including folder descendants) are eligible; existing baseline assets, reimports, scripts and vendor content are preserved.

`AngelsAutoRename.Inspect()` returns detached status/settings. `PreviewName` performs no account request: FILENAME formats its narrower supported kinds using explicit Category/Images/Audio; CODEX requires asynchronous evidence. CODEX chooses all three segments and considers every first-party non-code kind, including images/audio regardless of legacy Skip settings. Every eligible file receives a best estimate; uncertainty is labelled in results. Prefab root/filename correspondence uses Unity's prefab owner API; GUIDs and representative references are verified separately.

`AngelsCodexNaming.FindExecutable()` reads installed Windows paths. Await `CheckConnectionAsync(executable, cancellation)` for a separately reviewed synthetic account request; the result has Connected, Cancelled and Detail. Neither inspection nor connection checking enables naming. No credential storage, automatic installation, runtime AI or mandatory peer is added.

`InspectProjectContext()` returns Ready, CommandmentsVersion, PrimaryDocument, DocumentCount, Utf8Bytes and Detail after reading local entry/manifest-selected GameUse owners and the declared primary GDD. No account request, asset/supporting-document scan or file changes occur. Context and asset snapshots are rechecked after inference and before moves. Large source files use complete streamed hashes without a 64 MiB naming/review cutoff; preview, prompt and optional audio-decoder limits remain separate. Images send bounded previews; audio optionally sends actual recording excerpts through the OpenAI audio API before Codex naming; with audio analysis off it sends filename/clip metadata only. For actual analysis, native 24 kHz audio keeps each frame in the selected excerpts, and the encoder fills the final WAV buffer directly. See [PCM accuracy and allocation validation](Validation/AudioEncoding.json). Other assets send bounded metadata and applicable text/hierarchy evidence. Actual visible Odin boxes and green Complete/red Incomplete setup steps are part of this release; rendered evidence and remaining limits are recorded separately.

## Current-assets scan cost

Explicit current-assets scans resolve each candidate and saved exclusion GUID once for the read-only review. The scan preserves ordinal path order, exact individual-file exclusions and recursive folder exclusions. Working batches recheck live paths, exclusions and consent before applying changes. See the [scan-cost record](Validation/CurrentAssetScan.json).

## Guidance identity

Angels re-reads and hashes all active guidance bytes in their existing order on each consent check, including while current-asset naming waits for a reply. See [guidance allocation evidence](Validation/GuidanceFingerprints.json).

## Naming fingerprints

Naming evidence keeps the same uppercase SHA-256 text without separators. See the [format equivalence and allocation evidence](Validation/NamingFingerprintFormat.json).

## Primary design context rechecks

Angels applies the per-file naming bound before allocating a file snapshot. It rechecks every manifest and primary-document byte with a shared buffer of at most 8 KiB. The raw-byte identity and complete admitted texts are preserved. See [local context allocation evidence](Validation/PrimaryContextRead.json).

## Duplicate names

Filename previews reuse the reviewed type classification. Structured names retain authored spelling and normalize legacy numeric padding during a reviewed rename. See the [filename validation evidence](Validation/StructuredFilename.json).

Numeric suffixes are allocated without overwriting existing content; retain reviewed naming consent and path limits. Follow the [complete workflow and supported APIs](../README.md#duplicate-names).

## Actual audio analysis (optional)

Sound analysis is default-off and separately billed. Key setup, connection testing and reviewed naming consent remain separate; failures never trigger a paid automatic retry. Follow the [complete workflow and supported APIs](../README.md#actual-audio-analysis-optional).

## Current-assets scans, exclusions and progress

Scans require explicit scope and confirmation. Cancellation or failure preserves earlier completed changes and reports remaining work. Follow the [complete workflow and supported APIs](../README.md#current-assets-scans-exclusions-and-progress).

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
    /// <param name="selected">Caller-supplied Object input selecting the selected for this operation.</param>
    /// <returns>The ForgeOperationResult result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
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

The Git ignore installer follows God's local documentation authority. Modern copies require a valid AGENTS entry. Existing files are compared directly against the approved UTF-8 bytes with equivalent line endings. See [Git ignore comparison evidence](Validation/GitIgnorePayloadComparison.json).

FMOD attributes verification compares the final two effective rules. On Windows the append checks the existing file's hard-link count through the exclusive writer and refuses to modify a hard link. See [FMOD attributes verification](Validation/FmodAttributesSuffix.json).

Run `Tools~/Validate-Release.ps1 -RequireUnityEvidence` before publication. The check rejects stale identity/version/dependencies, unsupported operation claims, unclassified documentation, broken local links and Git source or compiler and functional results that do not match Unity evidence. `ReleaseDocumentation.json` identifies current guides and historical records. See `AIUsabilityValidation.json` for actual results and limits; a plan is not validation evidence.

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.angels",
  "packageVersion": "0.12.14",
  "dependencies": {
    "com.geurts.gameforge.god": "0.44.0",
    "com.unity.modules.audio": "1.0.0",
    "com.unity.modules.unitywebrequest": "1.0.0",
    "com.unity.modules.unitywebrequestaudio": "1.0.0"
  }
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->

## Supported module settings

This release supports God's legacy `{id, enabled, json}` envelope and optional integer `formatVersion: 1` markers in the envelope or object payload. Malformed JSON, wrong identities, unsupported versions and incompatible known field types/values block configuration-dependent use or writes with the exact file and reason. No automatic migration/reset occurs. Supported unknown members are retained; edits to collections containing unknown element fields are blocked when safe identity retention cannot be established. Older packages may discard newer fields, so use the owning newer package for those files.

Supported payload: AngelsAutoSortSettings: Enabled, SourceFolder, IncludeSubfolders, RenameEnabled, RenameRules and IgnoredGuids. Exclusions are bounded to 4096 syntactically valid Unity GUIDs; missing asset identities remain retained. CodexContext is bounded to 2000 characters. Disabled policies retain their reviewed configuration.

The Editor file is `ProjectSettings/GeurtsGameForge/com.geurts.gameforge.angels.json`; distributed-player overrides stay in their separate persistent-data directory. For manual repair, stop the affected module and close Unity, inspect only this owner's file and the fields above, optionally preserve your own copy outside the managed directory, then repair supported values or deliberately remove that exact file to request defaults. Removing it loses only this module's configuration. Reopen Unity and verify the module before enabling/saving. Other module files and gameplay saves are unaffected.

Continue to the [checked practical integration](GameIntegration.md) when implementing game behavior; source inspection alone is not a successful integration.

## Documentation registry compatibility

Angels 0.11.0 requires God 0.44.0. Setup readers use God’s shared validated package index for both the historical Markdown inventory and the explicitly declared schema-1 JSON registry. Guide, Git ignore and Git attributes payload versions and hashes are unchanged. A malformed declared registry stops setup without replacing user files. Registry bytes participate in reviewed guidance snapshots and naming-context identity. Naming still reads the same selected documentation owners and primary document; only their registered file and conditional-section metadata enters the prompt, labelled as a selected projection. Metadata does not replace reading applicable rule prose or expand project scanning.

## Single documentation entry compatibility

Portable root onboarding recognizes the exact historical selected-folder guide under Agent technique 1.5.0, and reports an edited or conflicting route for manual reconciliation. The native confirmation still owns the explicit migration. See [portable guide verification](Validation/PortableGuideMigration.json).

Commandments 0.68.0 uses AGENTS.md as its sole startup authority. Agent technique 1.5.0 supplies selected-folder guide template 1.2.0 and portable root template 1.2.0. Confirmed schema-4 content installation now installs the root route through God; the separate Angels actions remain available. New guides route directly to AGENTS.md. Explicit portable reinstallation recognizes exact historical guides and preserves surrounding user bytes; unsupported or conflicting routes stop without mutation. Historical documentation retains supported legacy templates. God 0.44.0 provides the shared entry-aware registry reader. Reading remains local/offline; package/content/guide updates retain their separate explicit actions and confirmations.

## Confirmation scheduling

Editor button actions open modal reviews after the requesting UI event finishes. Repeated requests cannot open duplicate queued reviews; cancellation retains existing content. Synchronous API callers must invoke modal workflows outside UI Toolkit event dispatch, for example through EditorApplication.delayCall.

## Game design file selection

The Windows **Add Markdown files to queue** picker supports one or several explicit `.md` sources in a single selection. Ctrl/Shift multi-selection and multi-file drag and drop feed the same reviewed queue. Cancel keeps prior selections. Selection never imports or changes design routing; **Import selected documents** remains separate and preserves the existing 32-source limit, primary selection, complete-batch validation and overwrite review. Programmatic callers retain `AngelsProjectTools.ImportGameDesign` with explicit source paths; no native picker or new unattended operation is required. Picker errors leave the queue intact and appear in the owning tool result.

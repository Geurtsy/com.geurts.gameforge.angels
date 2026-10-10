# AI usability in Geurts Game Forge Angels

Release 0.9.4. `ForgeCapabilities.json` is this release's machine-readable declaration. Read installed package metadata and discovered owner providers separately; declaration alone never proves readiness. Planned features remain unavailable. Consumers update manually from Git.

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
| `create_folders` | No inputs. Before each run, complete a fresh confirmed God Commandments Update and wait for verified four-target success; then execute this separate create-only action. Cancellation, failure or offline Update defers setup. | Execute |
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

## Automatic import policy and Codex setup

See [the setup-first workflow, data sharing and safeguards](../README.md#automatic-asset-organization-and-codex-naming). Commandments 0.59.0 / Forge Setup 1.8.2 are required. `AngelsAutoSort.EnableOrganization(sourceFolder, includeSubfolders, rules, firstPartyConfirmed, referencesReviewed)` reviews and saves both sorting and CODEX naming atomically. `AngelsAutoSort.Enable` and `AngelsAutoRename.Enable` remain supported for separate options, sharing one baseline, scope and guarded move. Disable drops queued work; no catch-up scan occurs. New imports and incoming user moves (including folder descendants) are eligible; existing baseline assets, reimports, scripts and vendor content are preserved.

`AngelsAutoRename.Inspect()` returns detached status/settings. `PreviewName` performs no account request: FILENAME formats its narrower supported kinds using explicit Category/Images/Audio; CODEX requires asynchronous evidence. CODEX chooses all three segments and considers every first-party non-code kind, including images/audio regardless of legacy Skip settings. Every eligible file receives a best estimate; uncertainty is labelled in results. Prefab root/filename correspondence uses Unity's prefab owner API; GUIDs and representative references are verified separately.

`AngelsCodexNaming.FindExecutable()` reads installed Windows paths. Await `CheckConnectionAsync(executable, cancellation)` for a separately reviewed synthetic account request; the result has Connected, Cancelled and Detail. Neither inspection nor connection checking enables naming. No credential storage, automatic installation, runtime AI or mandatory peer is added.

`InspectProjectContext()` returns Ready, CommandmentsVersion, PrimaryDocument, DocumentCount, Utf8Bytes and Detail after reading local entry/manifest-selected GameUse owners and the declared primary GDD. No account request, asset/supporting-document scan or file changes occur. Context and asset snapshots are rechecked after inference and before moves. Images send bounded previews; audio optionally sends actual recording excerpts through the OpenAI audio API before Codex naming; with audio analysis off it sends filename/clip metadata only. Other assets send bounded metadata and applicable text/hierarchy evidence. Actual visible Odin boxes and green Complete/red Incomplete setup steps are part of this release; rendered evidence and remaining limits are recorded separately.

## Duplicate names

Codex still estimates Type, Category and Description. Angels locally resolves occupied destinations as `TYPE_Category_Description_0`, then `_1`, `_2` and onward using the first available nonnegative number. Existing asset files, metadata, folders and pending destinations are protected. An existing canonical final numeric segment is retained without leading zeros when Codex changes Type, Category or Description or organization changes the destination folder. For example, `FX_Project_RawEffect_7` may become `FX_Spirits_OrbWavesAndSparks_7`; the prefab root matches. A collision with that numbered destination uses the first free number and reports the change without overwriting. Digits inside Description, such as `Sparks2D`, never supply a version. Number preservation remains subject to the existing name/path bounds; invalid or overlong proposals stop before mutation. Existing numbered names remain stable on repeat scans, even when the unsuffixed original was removed; a collision never creates nested numbers. Descriptive digits are retained. Prefab roots match the final numbered filename through Unity. Earlier completed files remain after cancellation or failure. Allocation is bounded to 16384 alternatives. Requires **Commandments 0.59.0 / Setup 1.8.2**; update guidance and review automatic enablement again after upgrading. Filename mode recognises documented numbered names and retains its narrower collision reporting.

## Actual audio analysis (optional)

Requires **Angels 0.9.4**, **Commandments 0.59.0 / Forge Setup 1.8.2**, Windows Credential Manager and an OpenAI API key with separate API billing. In Codex setup, open the actual Odin **Audio analysis** box, select **Analyse actual sound**, paste a key in the password field, **Save key securely**, then **Test audio connection**. The separate reviewed test sends a synthetic half-second tone, never project audio or GDD, and never enables renaming. Complete is green only after a verified connection; missing or unchecked setup remains written Incomplete. Saving/removing a key pauses automatic consent; review Renaming enablement again. Keys are per Windows user, outside the project, and never sent to Codex, serialized into Unity settings or written to logs/temp files. Removal affects only Angels' audio credential. Existing Codex sign-in is unchanged.

With audio analysis enabled, newly imported/moved audio and the explicit first-party rename scan first decode the actual recording without playback or importer changes. WAV/MP3/OGG/AIFF local decoding is supported, with 1â€“8 channels, 8â€“192 kHz, a 64 MiB source and 256 MiB decoded PCM bound. Readable imported audio can be sampled directly. Send up to 45 seconds at 24 kHz, 16-bit PCM: complete short clips, or three 15-second excerpts from start/middle/end. Stereo is preserved; recordings with more channels use the first two, explicitly labelled. Coverage and omitted gaps/channels are included in the prompt and recent result. Unsupported/oversized/failed decoding stops visibly before a paid request.

`gpt-audio-1.5` receives sound alone and returns bounded observations of effects, speech, music, ambience and uncertainty. The audio API does not receive the filename, Commandments or GDD. Codex then receives these untrusted observations with the complete byte-checked primary GDD and applicable Commandments and estimates Type, Category and Description. Spoken instructions are data only. Audible traits must support project vocabulary; uncertain identity remains a labelled descriptive estimate, never invented game intent. Naming and reorganising remain separate; reorganising alone does not analyse audio. Scripts, vendor files, fixed contracts and ignored identities remain protected.

One asset runs at a time. Local decoding has a 30-second limit; audio API and Codex each have a 120-second timeout. Cancellation, key/source/meta/context drift and invalid replies block stale naming; earlier changes remain. API failures stop honestly, with no paid automatic retry or silent metadata fallback. Large progress bars count completed assets, while stage text distinguishes preparing audio, analysing sound and matching the GDD. A connection check reports binary verified progress, not guessed network progress. Optional API use is separately billed from Codex account usage. Semantic accuracy is not calibrated or guaranteed; real audio-API acceptance is unverified until a key is configured in the product.

Public owner APIs: `AngelsAudioAnalysis.Inspect()`, `SaveApiKey(apiKey)`, `ForgetApiKey()` and `CheckConnectionAsync(cancellation)`. Set `AngelsRenameRules.AnalyseAudio` and its non-secret `AudioCredentialIdentity` from successful key setup before reviewed automatic enablement or `AngelsAssetBatch.RenameCurrent`. Default-off preserves the existing metadata workflow. No generic dispatched audio operation is advertised.

## Current-assets scans, exclusions and progress

After Codex, destination and first-party scope setup, save the **Ignore list** with its actual Odin boxed folder and individual-asset lists. Folder exclusions include descendants; saved GUIDs follow Unity moves and renames. They apply to both automatic policies and both current-assets scans. Scripts, vendor/generated/special content and fixed Bootstrap identities remain protected. Saving changed exclusions invalidates automatic consent and requires a fresh enablement review.

**Renaming** has its own enable/disable controls, **Search first-party folders and rename current assets**, cancel button and large percentage progress bar. The explicit scan searches recursively under `Assets/_Project`, preserving folder placement. Codex estimates Type, Category and Description for every eligible file. A legacy uncertainty reply receives a visibly labelled deterministic estimate from file kind/filename; no game identity is invented. Already matching names count as verified outcomes. **Reorganising** has its own equivalent controls, current-assets scan, cancel button and progress bar; it retains filenames and makes no naming requests. Compatible registered filename types guide destination purposes; already organised subfolders and authored UI/VFX/Testing/Concept domains retain their placement.

Scans require first-party ownership and reviewed name/string/path contracts plus a cancel-default review. They do not enable automatic policies or run at startup. Up to 16,384 discovered identities are supported. Current scans stream one asset/request at a time, allowing more than the automatic 128-pending-import bound. A scan pauses existing automatic consent to cancel conflicting work; review automatic enablement again afterwards. Progress is completed assets divided by the reviewed total; it does not guess subprocess progress. An operational failure stops visibly below 100 percent, and cancellation retains earlier changes. No paid automatic retry occurs. Status and the last 64 outcomes show results and remaining work. Ordinary physical input, semantic accuracy and real API sound identification remain unverified without a configured API key.

`AngelsAssetBatch.RenameCurrent(rules, referencesReviewed)` and `ReorganiseCurrent(referencesReviewed)` start the respective reviewed scan. `InspectRenaming()` / `InspectReorganising()` return measured snapshots without scanning; `Cancel()` cancels the owned current-assets batch. `Changed` publishes measured state changes. `InspectIgnoredAssetGuids()` reads saved exclusions; `SetIgnoredAssets(projectObjects)` saves explicit folder/file exclusions and invalidates automatic consent. Ignore lists are authored and saved in Angels; missing saved identities remain retained.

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

Run `Tools~/Validate-Release.ps1 -RequireUnityEvidence` before publication. The check rejects stale identity/version/dependencies, unsupported operation claims, unclassified documentation, broken local links and source fingerprints that do not match Unity evidence. `ReleaseDocumentation.json` identifies current guides and historical records. See `AIUsabilityValidation.json` for actual results and limits; a plan is not validation evidence.

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.angels",
  "packageVersion": "0.9.4",
  "dependencies": {
    "com.geurts.gameforge.god": "0.38.2",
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

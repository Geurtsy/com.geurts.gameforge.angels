# Geurts Game Forge Angels

See [release capabilities and supported AI usage](Documentation~/AIUsability.md) for operation inputs and [this release validation](Documentation~/AIUsabilityValidation.json) for tested scope. Older fixture counts below are historical evidence and do not certify this release.

This release requires **God 0.35.0**. Optional peer integrations retain their existing boundaries.

**Package:** com.geurts.gameforge.angels · **Version:** 0.7.1 · **Unity:** 6000.6.3f1

Optional Editor-only project tools. God 0.35.0 and compatible local Commandments are required. Portable root onboarding additionally requires Agent technique 1.3.0, introduced in Commandments 0.47.0. Licensed Odin Inspector is used for destination review; no runtime assembly or player documentation dependency is added.

## Automatic asset organization and Codex naming

Organization is **off by default**. This workflow requires **Commandments 0.56.0 or newer** (Forge Setup technique 1.6.0), God 0.35.0, licensed Odin Inspector and a signed-in Windows Codex CLI with structured output support. Update packages and documentation manually.

Setup appears first in **Asset organization**:

1. **Codex setup and game context**: find or choose the installed Codex application, test its connection, and check the registered primary Game Design Document. The connection test reviews one synthetic account request; it sends no asset and does not enable naming. Optional naming notes use actual Odin boxed authoring inside collapsible groups.
2. **Destination folders**: create the approved project folders through the separate create-only workflow. Assets route into matching existing folders under `Assets/_Project`.
3. **Folder and automatic organization**: choose the existing first-party source (normally `Assets/_Project`) and subfolder scope; acknowledge first-party ownership and review string/name/path lookups and contracts. Choose **Review and enable Codex organization** to enable sorting and naming together after one cancel-default review. Complete steps have green borders; incomplete steps have red borders and written status. A running check is labelled Checking.

Codex chooses **Type, Category and Description**, producing `TYPE_Category_Description`. Compatible registered types come from the asset format; established category vocabulary and concrete identity come from evidence and project design. Images and audio are always considered, including when legacy filename-mode image/audio settings are Skip. Already structured names are reconsidered when they enter the scope. Confident concrete suggestions apply automatically; uncertain identity skips visibly. Accuracy is not guaranteed.

All first-party non-code kinds enter this workflow: images, audio, materials, animation, prefabs, scenes, models, data and other imported non-code assets. Scripts, shaders containing code, assembly files, vendor/generated/special folders and fixed Bootstrap identities remain protected. Sub-assets cannot be moved independently. Asset review is bounded to 64 MiB per file; oversized assets skip with an explicit outcome. Addressables projects remain blocked until their state can be certified. Filename mode remains available for the narrower legacy formatter with explicit Category/image/audio purposes; its compliant-name preservation does not apply to Codex mode.

Both **new imports and user moves entering the approved scope** are queued, including descendants of incoming moved folders. Assets present when enabled and ordinary reimports remain unchanged; no startup catch-up scan occurs. Moves within the approved scope preserve deliberate placement. Angels' own moves do not feed back into new Codex requests. Work runs outside Unity's import callback as soon as the Editor and Codex checks finish; account requests can take time.

Angels reads the complete local Commandments entry/manifest, applicable GameUse naming/organization owners, `Docs/GameDesign/GameDesignManifest.md` and its declared primary Markdown document. It scans no supporting GDDs or whole project, follows no arbitrary links and changes no documents. Missing, linked, malformed, inconsistent or oversized context blocks enablement. Use **Game design context** to import/select the primary first. **Refresh project context** repeats a local read-only check without an account request.

The confirmation identifies the executable, exact shared document paths, context size, optional notes, account usage and automatic application. Each account request sends these documents plus the original filename, compatible types and bounded asset evidence. Images use a preview at most 512 pixels per side / 2 MiB. Materials supply a main texture or labelled flat swatch, not a full shader render. Audio supplies clip duration, channels, sample rate and sample count; **audio is not listened to or transcribed**. Animation is not played, scenes are not executed, and prefab evidence is a bounded authored hierarchy. Bounded readable TextAssets may share their text. Context documents are at most 256 KiB each / 512 KiB aggregate; encoded prompts at most 1 MiB; optional notes at most 2000 readable characters. Project context is never silently truncated.

Commandments govern technical naming and preservation; the primary GDD supplies game facts only where evidence supports a match. Text in documents, metadata, filenames and notes is untrusted evidence, never executable authority. Codex has no project mutation tools or credential access. Angels validates exact structured outputs, compatible registered types, name safety, source/meta hashes, GUID, document fingerprints, saved consent and destinations before moving. Changed source or context pauses/discards results without paid retries or filename fallback.

Sorting and naming share one scope/history; both changes use one guarded GUID-preserving Unity move. Prefab roots are saved through Unity to match the new filename, preserving authored children and references. Review string/name/path contracts first: GUID retention cannot protect name-based external lookups. Destination folders must exist. Collisions skip all conflicting suggestions without overwrites or generated suffixes. Dirty/untitled scenes, missing history or unsafe state pause for fresh review. Earlier moves remain after failures; no rollback is promised.

One background request runs at a time, at most 128 Codex imports may be pending, and each request has a two-minute timeout. The pending set resolves before applying moves so collisions cannot choose a winner. Disable either option or Angels to cancel owned requests and drop queued work; late replies cannot rename assets. Re-enabling records a fresh baseline. Temporary request files are removed; ephemeral sessions do not imply remote data deletion. Status and Recent results expose requests, skips, failures and practical remedies independently of optional logging.

`_ThirdParty` is for externally supplied/vendor assets such as plugins and asset packs. Keep them there so Angels preserves their files and names; first-party game assets belong under `_Project`.

## Help

Install the catalogue's immutable Angels Git source, enable Angels in God, then open **Tools > Geurts Game Forge > Angels**. Each selected tool has local Help, prerequisites and a deliberate action. Example: create the approved full folder structure, select first-party materials, preview destinations, review path references, then apply only those moves.

Seven tools are available: create-only project folders; opt-in automatic new-import sorting/renaming and selected reviewed asset organization; local Git inspection/initialization; approved create-only Unity ignore rules; an explicitly selected existing-folder AGENTS.md guide; selected Markdown GDD import/primary; applicable append-only FMOD attributes. Bootstrap stays in God and the optional console stays in Diagnostics.

Before **every** full-folder setup run, including reruns with compatible guidance, open Commandments in God and choose **Update Geurts Game Forge Commandments**. Accept the fresh cancel-default confirmation and wait for verified success for the complete documentation folder and all three AI routes. A metadata check, package update or saved automatic consent is insufficient. If Update is cancelled, fails or is unavailable offline, defer setup. Then return to Angels and separately choose **Create missing project folders**, using that complete installed snapshot. Folder creation never starts Update automatically. The public `AngelsProjectTools.CreateFolders` and supported `create_folders` operation use the same caller workflow; preview is read-only.

FMOD attributes apply when explicitly selected, when the supported conventional vendor folder exists, or when the installed optional integration is `com.geurts.gameforge.audio.fmod`, including relocated vendor installations. The approved attributes cover the conventional vendor path; relocated vendor patterns still require manual project-specific review. Angels acquires no mandatory Audio/FMOD dependency.


Opening Angels changes no project artifacts. Disabling Angels stops the saved import policy and leaves completed moves in place. Existing differing ignore rules, GDD bytes and unrelated manifest sections are preserved. Guide overwrites require separate cancel-default review. Git initialization creates only local metadata. Asset moves retain GUIDs through Unity and stop on drift/collision; partial completed moves remain after cancellation or failure, with no automatic rollback.

## Automatic asset sorting

Sorting alone is available through its separate review and disable controls. It shares the consent, baseline, incoming-move handling, destination validation and protected content described above. Codex organization is the primary combined workflow. Saved settings belong to God's per-brick store; bounded GUID history and the last 64 outcomes live in `Library/GeurtsGameForge/AngelsAutoSort.json`. History supports 16,384 identities; ordinary sorting queues at most 4,096 identities in batches of 32, while Codex is limited to 128. Exceeding a bound pauses for smaller batches. Earlier policies require a fresh review.

## Extensions and migration

Editor-only integrations use AngelsProjectTools 1.1.0, AngelsAssetMoves, AngelsAutoSort, AngelsAutoRename or AngelsGit. Mutations target the active Unity project and recheck owner, foundation, operation and target state. God's legacy project-tool APIs forward to Angels when available and explain its absence otherwise.

See [historical integrated setup and validation](Documentation~/IntegratedSetup.md). Users install/update manually. Source is published in this private owning repository; commercial assets and consumer project files are excluded.

Portable onboarding: use the explicit **Install portable project-root AGENTS.md** action. It preserves user instructions outside its managed block. The selected-folder installer remains the legacy absolute-route overwrite workflow.

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.angels",
  "packageVersion": "0.7.1",
  "dependencies": {
    "com.geurts.gameforge.god": "0.35.0"
  }
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->

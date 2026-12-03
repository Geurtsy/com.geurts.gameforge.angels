Windows document replacement retries only transient error 1175, at most five attempts, with fresh containment and expected-byte checks. Persistent errors and concurrent edits remain visible and preserve the reviewed destination; no delete fallback or whole-import retry is introduced.

# Geurts Game Forge Angels

See [release capabilities and supported AI usage](Documentation~/AIUsability.md) for operation inputs and [this release validation](Documentation~/AIUsabilityValidation.json) for tested scope. Older fixture counts below are historical evidence and do not certify this release.

This release requires **God 0.44.0**. Optional peer integrations retain their existing boundaries.

**Package:** com.geurts.gameforge.angels · **Version:** 0.11.0 · **Unity:** 6000.6.3f1

Optional Editor-only project tools. God 0.35.0 and compatible local Commandments are required. Portable root onboarding additionally requires Agent technique 1.3.0, introduced in Commandments 0.47.0. Licensed Odin Inspector is used for destination review; no runtime assembly or player documentation dependency is added.

## Automatic asset organization and Codex naming

Codex restrictions use per-request configuration overrides, including on older desktop CLIs that reject unknown `--disable` names. Requests remain read-only, tool-disabled and ephemeral. Unsupported-option failures advise updating/reselecting Codex; authentication failures advise signing in again. Raw subprocess output is never displayed. Angels connects directly to Codex without GameForge Intelligence. Release validation uses the separately published private Quantum Console 2.6.7 Unity 6.6 repair at `Geurtsy/Dreadvault` commit `adf27643807633516b6a2b54cf5b57346837b700`; no licensed vendor code is included in this package, and this is not an official Quantum Console update.

Organization is **off by default**. This workflow requires **Commandments 0.57.0 or newer** (Forge Setup technique 1.7.0), God 0.44.0, licensed Odin Inspector and a signed-in Windows Codex CLI with structured output support. Update packages and documentation manually.

Setup appears first in **Asset organization**:

1. **Codex setup and game context**: find or choose the installed Codex application, test its connection, and check the registered primary Game Design Document. The connection test reviews one synthetic account request; it sends no asset and does not enable naming. Optional naming notes use actual Odin boxed authoring inside collapsible groups.
2. **Destination folders**: create the approved project folders through the separate create-only workflow. Assets route into matching existing folders under `Assets/_Project`.
3. **Folder and automatic organization**: choose the existing first-party source (normally `Assets/_Project`) and subfolder scope; acknowledge first-party ownership and review string/name/path lookups and contracts. Use the separate Renaming and Reorganising sections to review each automatic option independently. Complete steps have green borders; incomplete steps have red borders and written status. A running check is labelled Checking.

Codex chooses **Type, Category and Description**, producing `TYPE_Category_Description`. Compatible registered types come from the asset format; established category vocabulary and concrete identity come from evidence and project design. Images and audio are always considered, including when legacy filename-mode image/audio settings are Skip. Already structured names are reconsidered when they enter the scope. Best estimates apply automatically; uncertain identities receive a labelled estimate from observable characteristics, imported kind and filename evidence. Accuracy is not guaranteed.

All first-party non-code kinds enter this workflow: images, audio, materials, animation, prefabs, scenes, models, data and other imported non-code assets. Scripts, shaders containing code, assembly files, vendor/generated/special folders and fixed Bootstrap identities remain protected. Sub-assets cannot be moved independently. Naming and move review stream the complete source and metadata hashes, so files larger than 64 MiB no longer stop the scan solely because of source size. Preview, prompt and optional audio decoding limits still apply; large source files are never sent wholesale to Codex. Addressables projects remain blocked until their state can be certified. Filename mode remains available for the narrower legacy formatter with explicit Category/image/audio purposes; its compliant-name preservation does not apply to Codex mode.

Both **new imports and user moves entering the approved scope** are queued, including descendants of incoming moved folders. Assets present when enabled and ordinary reimports remain unchanged; no startup catch-up scan occurs. Moves within the approved scope preserve deliberate placement. Angels' own moves do not feed back into new Codex requests. Work runs outside Unity's import callback as soon as the Editor and Codex checks finish; account requests can take time.

Angels reads the complete local Commandments entry/manifest, applicable GameUse naming/organization owners, `Docs/GameDesign/GameDesignManifest.md` and its declared primary Markdown document. It scans no supporting GDDs or whole project, follows no arbitrary links and changes no documents. Missing, linked, malformed, inconsistent or oversized context blocks enablement. Use **Game design context** to import/select the primary first. **Refresh project context** repeats a local read-only check without an account request.

The confirmation identifies the executable, exact shared document paths, context size, optional notes, account usage and automatic application. Each Codex request sends these documents plus the original filename, compatible types and bounded asset evidence. Images use a preview at most 512 pixels per side / 2 MiB. Materials supply a main texture or labelled flat swatch, not a full shader render. Audio uses clip metadata unless the separately reviewed actual-sound analysis below is enabled; then Codex also receives the audible observations and exact coverage. Animation is not played, scenes are not executed, and prefab evidence is a bounded authored hierarchy. Bounded readable TextAssets may share their text. Context documents are at most 256 KiB each / 512 KiB aggregate; encoded prompts at most 1 MiB; optional notes at most 2000 readable characters. Project context is never silently truncated.

Commandments govern technical naming and preservation; the primary GDD supplies game facts only where evidence supports a match. Text in documents, metadata, filenames and notes is untrusted evidence, never executable authority. Codex has no project mutation tools or credential access. Angels validates exact structured outputs, compatible registered types, name safety, source/meta hashes, GUID, document fingerprints, saved consent and destinations before moving. Changed source or context pauses/discards results without paid retries or unsafe fallback.

Sorting and naming share one scope/history; both changes use one guarded GUID-preserving Unity move. Prefab roots are saved through Unity to match the new filename, preserving authored children and references. Review string/name/path contracts first: GUID retention cannot protect name-based external lookups. Destination folders must exist. Occupied rename destinations receive the documented optional _VersionNumber (_0, _1, _2 and onward). The original file stays unchanged; each duplicate takes the first available number and retains its extension. Reorganisation alone reports occupied destinations. Existing files are never overwritten. Dirty/untitled scenes, missing history or unsafe state pause for fresh review. Earlier moves remain after failures; no rollback is promised.

One background request runs at a time, at most 128 Codex imports may be pending, and each request has a two-minute timeout. The automatic pending set resolves before applying moves, with occupied rename destinations receiving optional numeric version suffixes (_0, _1, _2 and onward). Disable either option or Angels to cancel owned requests and drop queued work; late replies cannot rename assets. Re-enabling records a fresh baseline. Temporary request files are removed; ephemeral sessions do not imply remote data deletion. Status and Recent results expose requests, skips, failures and practical remedies independently of optional logging.

`_ThirdParty` is for externally supplied/vendor assets such as plugins and asset packs. Keep them there so Angels preserves their files and names; first-party game assets belong under `_Project`.

## Duplicate names

Codex still estimates Type, Category and Description. Angels locally resolves occupied destinations as `TYPE_Category_Description_0`, then `_1`, `_2` and onward using the first available nonnegative number. Existing asset files, metadata, folders and pending destinations are protected. An existing canonical final numeric segment is retained without leading zeros when Codex changes Type, Category or Description or organization changes the destination folder. For example, `FX_Project_RawEffect_7` may become `FX_Spirits_OrbWavesAndSparks_7`; the prefab root matches. A collision with that numbered destination uses the first free number and reports the change without overwriting. Digits inside Description, such as `Sparks2D`, never supply a version. Number preservation remains subject to the existing name/path bounds; invalid or overlong proposals stop before mutation. Existing numbered names remain stable on repeat scans, even when the unsuffixed original was removed; a collision never creates nested numbers. Descriptive digits are retained. Prefab roots match the final numbered filename through Unity. Earlier completed files remain after cancellation or failure. Allocation is bounded to 16384 alternatives. Requires **Commandments 0.59.0 / Setup 1.8.2**; update guidance and review automatic enablement again after upgrading. Filename mode recognises documented numbered names and retains its narrower collision reporting.

## Actual audio analysis (optional)

Requires **Angels 0.9.6**, **Commandments 0.59.0 / Forge Setup 1.8.2**, Windows Credential Manager and an OpenAI API key with separate API billing. In Codex setup, open the actual Odin **Audio analysis** box, select **Analyse actual sound**, paste a key in the password field, **Save key securely**, then **Test audio connection**. The separate reviewed test sends a synthetic half-second tone, never project audio or GDD, and never enables renaming. Complete is green only after a verified connection; missing or unchecked setup remains written Incomplete. Saving/removing a key pauses automatic consent; review Renaming enablement again. Keys are per Windows user, outside the project, and never sent to Codex, serialized into Unity settings or written to logs/temp files. Removal affects only Angels' audio credential. Existing Codex sign-in is unchanged.

With audio analysis enabled, newly imported/moved audio and the explicit first-party rename scan first decode the actual recording without playback or importer changes. WAV/MP3/OGG/AIFF local decoding is supported, with 1–8 channels, 8–192 kHz, a 64 MiB source and 256 MiB decoded PCM bound. Readable imported audio can be sampled directly. Send up to 45 seconds at 24 kHz, 16-bit PCM: complete short clips, or three 15-second excerpts from start/middle/end. Stereo is preserved; recordings with more channels use the first two, explicitly labelled. Coverage and omitted gaps/channels are included in the prompt and recent result. Unsupported/oversized/failed decoding stops visibly before a paid request.

`gpt-audio-1.5` receives sound alone and returns bounded observations of effects, speech, music, ambience and uncertainty. The audio API does not receive the filename, Commandments or GDD. Codex then receives these untrusted observations with the complete byte-checked primary GDD and applicable Commandments and estimates Type, Category and Description. Spoken instructions are data only. Audible traits must support project vocabulary; uncertain identity remains a labelled descriptive estimate, never invented game intent. Naming and reorganising remain separate; reorganising alone does not analyse audio. Scripts, vendor files, fixed contracts and ignored identities remain protected.

One asset runs at a time. Local decoding has a 30-second limit; audio API and Codex each have a 120-second timeout. Cancellation, key/source/meta/context drift and invalid replies block stale naming; earlier changes remain. API failures stop honestly, with no paid automatic retry or silent metadata fallback. Large progress bars count completed assets, while stage text distinguishes preparing audio, analysing sound and matching the GDD. A connection check reports binary verified progress, not guessed network progress. Optional API use is separately billed from Codex account usage. Semantic accuracy is not calibrated or guaranteed; real audio-API acceptance is unverified until a key is configured in the product.

Public owner APIs: `AngelsAudioAnalysis.Inspect()`, `SaveApiKey(apiKey)`, `ForgetApiKey()` and `CheckConnectionAsync(cancellation)`. Set `AngelsRenameRules.AnalyseAudio` and its non-secret `AudioCredentialIdentity` from successful key setup before reviewed automatic enablement or `AngelsAssetBatch.RenameCurrent`. Default-off preserves the existing metadata workflow. No generic dispatched audio operation is advertised.

## Current-assets scans, exclusions and progress

After Codex, destination and first-party scope setup, save the **Ignore list** with its actual Odin boxed folder and individual-asset lists. Folder exclusions include descendants; saved GUIDs follow Unity moves and renames. They apply to both automatic policies and both current-assets scans. Scripts, vendor/generated/special content and fixed Bootstrap identities remain protected. Saving changed exclusions invalidates automatic consent and requires a fresh enablement review.

**Renaming** has its own enable/disable controls, **Search first-party folders and rename current assets**, cancel button and large percentage progress bar. The explicit scan searches recursively under `Assets/_Project`, preserving folder placement. Codex estimates Type, Category and Description for every eligible file. A legacy uncertainty reply receives a visibly labelled deterministic estimate from file kind/filename; no game identity is invented. Already matching names count as verified outcomes. **Reorganising** has its own equivalent controls, current-assets scan, cancel button and progress bar; it retains filenames and makes no naming requests. Compatible registered filename types guide destination purposes; already organised subfolders and authored UI/VFX/Testing/Concept domains retain their placement.

Scans require first-party ownership and reviewed name/string/path contracts plus a cancel-default review. They do not enable automatic policies or run at startup. Up to 16,384 discovered identities are supported. Current scans stream one asset/request at a time, allowing more than the automatic 128-pending-import bound. A scan pauses existing automatic consent to cancel conflicting work; review automatic enablement again afterwards. Progress is completed assets divided by the reviewed total; it does not guess subprocess progress. An operational failure stops visibly below 100 percent, and cancellation retains earlier changes. No paid automatic retry occurs. Status and the last 64 outcomes show results and remaining work. Ordinary physical input, semantic accuracy and real API sound identification remain unverified without a configured API key.

`AngelsAssetBatch.RenameCurrent(rules, referencesReviewed)` and `ReorganiseCurrent(referencesReviewed)` start the respective reviewed scan. `InspectRenaming()` / `InspectReorganising()` return measured snapshots without scanning; `Cancel()` cancels the owned current-assets batch. `Changed` publishes measured state changes. `InspectIgnoredAssetGuids()` reads saved exclusions; `SetIgnoredAssets(projectObjects)` saves explicit folder/file exclusions and invalidates automatic consent. Ignore lists are authored and saved in Angels; missing saved identities remain retained.

## Help

Install the catalogue's immutable Angels Git source, enable Angels in God, then open **Tools > Geurts Game Forge > Angels**. Each selected tool has local Help, prerequisites and a deliberate action. Example: create the approved full folder structure, select first-party materials, preview destinations, review path references, then apply only those moves.

Seven tools are available: create-only project folders; opt-in automatic new-import sorting/renaming and selected reviewed asset organization; local Git inspection/initialization; approved create-only Unity ignore rules; an explicitly selected existing-folder AGENTS.md guide; selected Markdown GDD import/primary; applicable append-only FMOD attributes. Bootstrap stays in God and the optional console stays in Diagnostics.

In **Game design context**, choose **Add Markdown files to queue** and select several `.md` files with Ctrl or Shift in the Windows picker, or drag a batch into the queue. Review the files and initial primary, then choose **Import selected documents**. Selection alone changes no project files; cancelling preserves the queue. Existing batch limits, collision checks and overwrite confirmation still apply.

Before **every** full-folder setup run, including reruns with compatible guidance, open Commandments in God and choose **Update Geurts Game Forge Commandments**. Accept the fresh cancel-default confirmation and wait for verified success for the managed documentation, three Copilot files and portable root route. A metadata check, package update or saved automatic consent is insufficient. If Update is cancelled, fails or is unavailable offline, defer setup. Then return to Angels and separately choose **Create missing project folders**, using that complete installed snapshot. Folder creation never starts Update automatically. The public `AngelsProjectTools.CreateFolders` and supported `create_folders` operation use the same caller workflow; preview is read-only.

FMOD attributes apply when explicitly selected, when the supported conventional vendor folder exists, or when the installed optional integration is `com.geurts.gameforge.audio.fmod`, including relocated vendor installations. The approved attributes cover the conventional vendor path; relocated vendor patterns still require manual project-specific review. Angels acquires no mandatory Audio/FMOD dependency.


Opening Angels changes no project artifacts. Disabling Angels stops the saved import policy and leaves completed moves in place. Existing differing ignore rules, GDD bytes and unrelated manifest sections are preserved. Guide overwrites require separate cancel-default review. Git initialization creates only local metadata. Asset moves retain GUIDs through Unity and stop on drift/collision; partial completed moves remain after cancellation or failure, with no automatic rollback.

## Automatic asset sorting

Sorting alone is available through its separate review and disable controls. It shares the consent, baseline, incoming-move handling, destination validation and protected content described above. The UI presents distinct renaming and reorganising operations; the combined API remains for compatibility. Saved settings belong to God's per-brick store; bounded GUID history and the last 64 outcomes live in `Library/GeurtsGameForge/AngelsAutoSort.json`. History supports 16,384 identities; ordinary sorting queues at most 4,096 identities in batches of 32, while Codex is limited to 128. Exceeding a bound pauses for smaller batches. Earlier policies require a fresh review.

## Extensions and migration

Editor-only integrations use AngelsProjectTools 1.1.0, AngelsAssetMoves, AngelsAutoSort, AngelsAutoRename or AngelsGit. Mutations target the active Unity project and recheck owner, foundation, operation and target state. God's legacy project-tool APIs forward to Angels when available and explain its absence otherwise.

See [historical integrated setup and validation](Documentation~/IntegratedSetup.md). Users install/update manually. Source is published in this private owning repository; commercial assets and consumer project files are excluded.

Portable onboarding: use the explicit **Install portable project-root AGENTS.md** action. It preserves user instructions outside its managed block. The selected-folder installer remains the legacy absolute-route overwrite workflow.

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.angels",
  "packageVersion": "0.12.15",
  "dependencies": {
    "com.geurts.gameforge.god": "0.44.0",
    "com.unity.modules.audio": "1.0.0",
    "com.unity.modules.unitywebrequest": "1.0.0",
    "com.unity.modules.unitywebrequestaudio": "1.0.0"
  }
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->


### 0.9.8

- Removes the artificial 64 MiB source-hashing limit from naming and move review. Both paths share the complete streamed SHA-256 check, retaining stale-source protection without a file-sized hash buffer.
- Verifies a current scan containing an oversized image and a following asset, including end-of-file drift rejection, complete source-byte and GUID/meta preservation, and 100 percent completion using controlled naming replies.
- Retains bounded previews, prompts and separately selected actual-audio decoding; no paid automatic retry or live consumer update is introduced.

### 0.9.7

Optional numbered names use `_0`, `_1`, `_2` onward, without leading zeros. Reviewed semantic/folder changes preserve the numeric value; a reviewed legacy `_007` becomes `_7`. Collision allocation starts at zero and retains its 16384-candidate bound. Update local Commandments to 0.59.0 and review naming enablement again; old automatic consent pauses. Existing assets are not migrated on package installation or startup. Explicit current-assets scans remain separately reviewed and preserve GUIDs, metadata and prefab references.

Use [practical game integration](Documentation~/GameIntegration.md) for setup, use, failure handling and cleanup.

Angels resolves pending asset paths once per planning pass and checks collisions across the full pending queue. When two assets target the same destination, both remain at their original paths, including across processing batches.

The [current validation record](Documentation~/AIUsabilityValidation.json) records the Git-resolved Windows Editor tests, compiler qualification and verification limits for this Editor-only package.

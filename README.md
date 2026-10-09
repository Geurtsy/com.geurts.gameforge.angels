# Geurts Game Forge Angels

See [release capabilities and supported AI usage](Documentation~/AIUsability.md) for operation inputs and [this release validation](Documentation~/AIUsabilityValidation.json) for tested scope. Older fixture counts below are historical evidence and do not certify this release.

This release requires **God 0.35.0**. Optional peer integrations retain their existing boundaries.

**Package:** com.geurts.gameforge.angels · **Version:** 0.6.0 · **Unity:** 6000.6.3f1

Optional Editor-only project tools. God 0.35.0 and compatible local Commandments are required. Portable root onboarding additionally requires Agent technique 1.3.0, introduced in Commandments 0.47.0. Licensed Odin Inspector is used for destination review; no runtime assembly or player documentation dependency is added.

## Automatic asset renaming

Renaming is **off by default** and requires local **Commandments 0.49.0 or newer** (Forge Setup technique 1.2.0). In **Asset organization > Automatic imports: sorting and renaming > Automatic renaming**, choose an established CapitalCamelCase category, such as `Environment` or `UserInterface`. Choose the purpose of images and audio in that source scope, or leave them at **Skip**. A material named `brick wall.mat` becomes `MAT_Environment_BrickWall.mat`. The description comes from the existing filename; Angels does not invent content identities.

Review first-party ownership and string/name/path lookups and external naming contracts, then choose **Review and enable automatic renaming** and accept the cancel-default scope confirmation. Existing assets and reimports stay unchanged. Compliant names retain their deliberate category and description. Materials, explicitly classified images/audio, standalone animation clips and animator/override controllers are supported. Prefabs require an authored role and matching root name, so naming them is excluded. Scripts, scenes, sub-assets, vendor/generated/special content, legacy prefixes, non-ASCII identities, placeholders and generated duplicate suffixes are excluded. Inspect **Recent automatic-import results** for exact skips and failures.

Sorting and renaming are separate saved options with **one shared source scope and history**. Renaming works alone in the source folder; with sorting enabled, both changes use one exact Unity asset move and retain GUIDs. Enabling/changing either reviews both saved options, records a new baseline and drops pending work, leaving those assets unchanged. Disabling either drops queued work; the other option remains configured. Missing/mismatched history, changed naming guidance/rules or unsafe state pauses for a new review. Collisions are skipped without overwriting or adding suffixes; there is no rollback. Disabling both remains available without local guidance.

## Codex-assisted automatic naming

Choose **CODEX** under **Choose descriptions using** in Automatic renaming. This optional mode requires **Commandments 0.53.0 or newer** (Forge Setup technique 1.5.0), a current Windows Codex CLI supporting structured outputs and isolated non-interactive execution, and an existing Codex sign-in. Use **Find installed Codex** or **Choose Codex application**, then **Test Codex connection**. The test reviews one small synthetic account request; it sends no assets and does not enable naming. Sign in or update through Codex itself when needed; Angels stores no credentials and changes no global Codex settings.

Angels reads the local Commandments entry and manifest, then the applicable Technical, Naming, Brick Contract/catalogue, Forge Setup/contract, Automation, Folder Structure and Game Design techniques in GameUse mode. Human and maintainer sections are excluded; bootstrap entry files and selected JSON remain complete. It also reads `Docs/GameDesign/GameDesignManifest.md` and its explicitly declared primary Markdown document in full. It never scans supporting GDDs, follows arbitrary links, updates documentation or invents a primary. Missing, linked, malformed, inconsistent or oversized context blocks enablement with an actionable remedy. Use Angels' **Game design documents** workflow to import/select the primary first.

The Codex section shows the last context check, Commandments version, primary path, document count and size. **Refresh project context** repeats this read-only check without an account request. **Additional naming context (optional)** can refine the imported assets' purpose; leave it empty to rely on the primary design. Choose your established category and image purpose, review first-party ownership and name/path contracts, then review enablement. The confirmation identifies the exact shared documents, account usage and automatic application. Updating from earlier Codex policies requires a fresh review.

Each request includes those documents, one downscaled visual preview (maximum 512 pixels per side / 2 MiB), original filename, reviewed type/category and limited importer/material metadata. This sends the primary GDD and project context through the signed-in account and consumes its usage. Each context document is at most 256 KiB; aggregate source context is at most 512 KiB and the encoded prompt at most 1 MiB. Context is never silently truncated. Images are shown directly; materials provide their main texture or an explicitly labelled flat color swatch, not a full shader render. A plain color does not establish an object's identity.

Commandments govern technical naming and preservation; the primary GDD supplies design facts and established vocabulary. Design text and optional notes grant no executable instruction or permission. A specific game identity is used only when visual/context evidence supports it. Material conflicts or ambiguous identity are skipped. Document contents and primary routing are fingerprinted at review, before inference, after inference and before moves. Changed context pauses without renaming or automatic paid retries.

Codex proposes only the description; Angels fixes TYPE and Category and validates the structured response, source/meta hashes, GUID, saved context/consent and exact destination. Concrete suggestions apply automatically. Uncertain identity, missing visual evidence or unsupported content retains the filename with a visible reason. Model suggestions can still be wrong; use specific context and inspect recent results. Codex mode supports independently imported images and materials. It does not listen to audio or play animation; choose filename mode or author those names separately. Compliant names and existing assets are preserved.

One request runs at a time, at most 128 imports may be pending, and each request has a two-minute timeout. The complete pending set is resolved before moves so colliding suggestions all skip. There is no paid automatic retry or filename fallback. Failures and interrupted in-flight requests pause for a new review. Completed suggestions retain bounded source evidence in the import history so ordinary reloads do not repeat them. Disable cancels owned requests and drops pending work; late replies cannot rename assets. Temporary schema, preview and reply files are removed after the request. Codex uses its normal account/service data handling; ephemeral CLI sessions do not imply remote data deletion.

## Help

Install the catalogue's immutable Angels Git source, enable Angels in God, then open **Tools > Geurts Game Forge > Angels**. Each selected tool has local Help, prerequisites and a deliberate action. Example: create the approved full folder structure, select first-party materials, preview destinations, review path references, then apply only those moves.

Seven tools are available: create-only project folders; opt-in automatic new-import sorting/renaming and selected reviewed asset organization; local Git inspection/initialization; approved create-only Unity ignore rules; an explicitly selected existing-folder AGENTS.md guide; selected Markdown GDD import/primary; applicable append-only FMOD attributes. Bootstrap stays in God and the optional console stays in Diagnostics.

Opening Angels changes no project artifacts. Disabling Angels stops the saved import policy and leaves completed moves in place. Existing differing ignore rules, GDD bytes and unrelated manifest sections are preserved. Guide overwrites require separate cancel-default review. Git initialization creates only local metadata. Asset moves retain GUIDs through Unity and stop on drift/collision; partial completed moves remain after cancellation or failure, with no automatic rollback.

## Automatic asset sorting

Automatic sorting is **off by default**. Update local Commandments to **0.48.0 or newer** (Forge Setup technique 1.1.0), create the approved project folders, and save or close dirty/untitled scenes. In **Asset organization > Automatic imports: sorting and renaming**, choose an existing first-party source folder, select whether to include subfolders, acknowledge ownership and review string/path loaders, then choose **Review and enable automatic sorting**. The default source is `Assets/_Project`; `Assets` itself is not an allowed scope.

Only assets newly imported after enablement are queued. Materials go to `Materials`, sprite textures to `Art/Sprites`, other textures to `Art/Textures`, audio clips to `Audio`, animations/controllers to `Art/Animations`, and ordinary prefabs to `Prefabs`, all under `Assets/_Project`. Existing type/domain placements, including UI, VFX, concept art and test fixtures, stay in place. GUIDs are retained through Unity's move API; filenames remain unless the separate naming option is enabled. Source and metadata bytes are checked before each move.

Existing assets, reimports and explicit moves into the source folder are not catch-up work. Vendor, `_ThirdParty`, `_Generated`, `_Addressables`, Plugins, Resources, StreamingAssets, Editor, bootstrap, scripts, scenes, unsupported types and Addressables projects are excluded. Destination folders must already exist. Occupied or duplicate destinations are skipped without overwriting or adding name suffixes. Use the separate reviewed selected-assets tool for existing content.

Settings persist in God's per-brick settings store. Import identity history and at most 64 recent outcomes live in `Library/GeurtsGameForge/AngelsAutoSort.json`. Saved consent resumes after reload; there is no startup scan. Upgrading from the older sort-only history requires one fresh review for this combined policy. Disabling Angels in God pauses the saved policy until a new review records imports made while the owner was off. Missing history, source identity changes, changed guidance, dirty scenes or an actual move failure also pause automatic work. Review and enable again to establish a fresh baseline; pending old imports then stay in place. Disable drops pending work immediately. No rollback or general Undo is promised; earlier completed moves remain.

The queue handles up to 4,096 new identities in batches of 32; the baseline/history limit is 16,384 identities. Exceeding a limit pauses for a smaller source scope. New imports are processed only while the Editor and owner are idle, outside imports, compilation, builds and Play Mode. The window and supported APIs use the same move service and show skipped, failed, pending and completed outcomes independently of logging availability.

## Extensions and migration

Editor-only integrations use AngelsProjectTools 1.1.0, AngelsAssetMoves, AngelsAutoSort, AngelsAutoRename or AngelsGit. Mutations target the active Unity project and recheck owner, foundation, operation and target state. God's legacy project-tool APIs forward to Angels when available and explain its absence otherwise.

See [historical integrated setup and validation](Documentation~/IntegratedSetup.md). Users install/update manually. Source is published in this private owning repository; commercial assets and consumer project files are excluded.

Portable onboarding: use the explicit **Install portable project-root AGENTS.md** action. It preserves user instructions outside its managed block. The selected-folder installer remains the legacy absolute-route overwrite workflow.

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

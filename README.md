# Geurts Game Forge Angels

See [release capabilities and supported AI usage](Documentation~/AIUsability.md) for operation inputs and [this release validation](Documentation~/AIUsabilityValidation.json) for tested scope. Older fixture counts below are historical evidence and do not certify this release.

This release requires **God 0.35.0**. Optional peer integrations retain their existing boundaries.

**Package:** com.geurts.gameforge.angels · **Version:** 0.3.0 · **Unity:** 6000.6.3f1

Optional Editor-only project tools. God 0.35.0 and compatible local Commandments are required. Portable root onboarding additionally requires Agent technique 1.3.0, introduced in Commandments 0.47.0. Licensed Odin Inspector is used for destination review; no runtime assembly or player documentation dependency is added.

## Help

Install the catalogue's immutable Angels Git source, enable Angels in God, then open **Tools > Geurts Game Forge > Angels**. Each selected tool has local Help, prerequisites and a deliberate action. Example: create the approved full folder structure, select first-party materials, preview destinations, review path references, then apply only those moves.

Seven tools are available: create-only project folders; opt-in automatic new-import sorting and selected reviewed asset organization; local Git inspection/initialization; approved create-only Unity ignore rules; an explicitly selected existing-folder AGENTS.md guide; selected Markdown GDD import/primary; applicable append-only FMOD attributes. Bootstrap stays in God and the optional console stays in Diagnostics.

Opening Angels changes no project artifacts. Disabling Angels stops the saved import policy and leaves completed moves in place. Existing differing ignore rules, GDD bytes and unrelated manifest sections are preserved. Guide overwrites require separate cancel-default review. Git initialization creates only local metadata. Asset moves retain GUIDs through Unity and stop on drift/collision; partial completed moves remain after cancellation or failure, with no automatic rollback.

## Automatic asset sorting

Automatic sorting is **off by default**. Update local Commandments to **0.48.0 or newer** (Forge Setup technique 1.1.0), create the approved project folders, and save or close dirty/untitled scenes. In **Asset organization > Automatic sorting of new imports**, choose an existing first-party source folder, select whether to include subfolders, acknowledge ownership and review string/path loaders, then choose **Review and enable automatic sorting**. The default source is `Assets/_Project`; `Assets` itself is not an allowed scope.

Only assets newly imported after enablement are queued. Materials go to `Materials`, sprite textures to `Art/Sprites`, other textures to `Art/Textures`, audio clips to `Audio`, animations/controllers to `Art/Animations`, and ordinary prefabs to `Prefabs`, all under `Assets/_Project`. Existing type/domain placements, including UI, VFX, concept art and test fixtures, stay in place. Filenames and GUIDs are retained through Unity's move API. Source and metadata bytes are checked before each move.

Existing assets, reimports and explicit moves into the source folder are not catch-up work. Vendor, `_ThirdParty`, `_Generated`, `_Addressables`, Plugins, Resources, StreamingAssets, Editor, bootstrap, scripts, scenes, unsupported types and Addressables projects are excluded. Destination folders must already exist. Occupied or duplicate destinations are skipped without overwriting or adding name suffixes. Use the separate reviewed selected-assets tool for existing content.

Settings persist in God's per-brick settings store. Import identity history and at most 64 recent outcomes live in `Library/GeurtsGameForge/AngelsAutoSort.json`. Saved consent resumes after reload; there is no startup scan. Disabling Angels in God pauses the saved policy until a new review records imports made while the owner was off. Missing history, source identity changes, changed guidance, dirty scenes or an actual move failure also pause automatic work. Review and enable again to establish a fresh baseline; pending old imports then stay in place. Disable drops pending work immediately. No rollback or general Undo is promised; earlier completed moves remain.

The queue handles up to 4,096 new identities in batches of 32; the baseline/history limit is 16,384 identities. Exceeding a limit pauses for a smaller source scope. New imports are processed only while the Editor and owner are idle, outside imports, compilation, builds and Play Mode. The window and supported APIs use the same move service and show skipped, failed, pending and completed outcomes independently of logging availability.

## Extensions and migration

Editor-only integrations use AngelsProjectTools 1.1.0, AngelsAssetMoves, AngelsAutoSort or AngelsGit. Mutations target the active Unity project and recheck owner, foundation, operation and target state. God's legacy project-tool APIs forward to Angels when available and explain its absence otherwise.

See [historical integrated setup and validation](Documentation~/IntegratedSetup.md). Users install/update manually. Source is published in this private owning repository; commercial assets and consumer project files are excluded.

Portable onboarding: use the explicit **Install portable project-root AGENTS.md** action. It preserves user instructions outside its managed block. The selected-folder installer remains the legacy absolute-route overwrite workflow.

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.angels",
  "packageVersion": "0.3.0",
  "dependencies": {
    "com.geurts.gameforge.god": "0.35.0"
  }
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->

# Practical game integration

Select the latest compatible released package and its exact immutable Git source from the [current Commandments catalogue](https://github.com/Geurtsy/GeurtsGameForge_Commandments/blob/main/GeurtsTechniques/GeurtsBrickCatalogue.json). Install through God or Unity Package Manager, then verify resolved package versions and compilation. Catalogue refresh alone does not install packages. Dependency versions below are minimum requirements, not current installation recommendations.

## Organize explicitly selected game assets

1. In the Editor, acquire compatible local Commandments through God and read its folder/naming selection. Save relevant scenes and finish compilation/imports. Angels is optional maintenance; it never replaces the runtime game integration or God setup owners.
2. Use Angels' no-code asset preview/review/apply window for normal work. For explicit Codex automation call GameAssetOrganization.Preview with only the user's selected asset paths. Read each row's supported state, source, destination, GUID, reason, risks and outcome. Preview changes no asset files and is not permission to apply.
3. Let the user review selections, destinations and string/path-based loaders, setting PathReferencesReviewed only after actual review. Keep original rows so source/meta/guidance drift checks still work. Call ApplyReviewed only after authorization; the existing cancel-default confirmation remains in force.
4. Inspect the returned actual or partial result and each GUID's Unity path. Cancellation or failure may leave already completed moves; no general rollback or Undo is promised. Resolve the result and create a fresh preview before any retry. Do not automatically enable background auto-sort or auto-rename. Preserve unselected user content.

The fixture exercises one disposable real Material asset, preview, cancellation, controlled confirmation, move, GUID and exact meta-byte preservation. Controlled test confirmation is not human approval and must never be copied into game/project automation. Unity physical-input and desktop visual acceptance are separate checks. Keep this Editor code outside runtime assemblies.

## Checked source and fixture

This standalone example is outside normal package import. For a deliberate custom extension, adapt the source into the game's existing Scripts location, with the owning package assembly reference. For Editor-only workflows use its Editor subfolder. Create only missing folder-template paths; reuse existing ones and keep foreseeable absolute/generated paths below 260 characters. No example installs optional peers, rewrites scenes or invents game policy. Test source belongs only in a disposable test assembly, never in shipped game code.

<!-- GEURTS-EXAMPLE: Tools~/Examples/GameIntegrationRecipe.cs -->
```csharp
// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System.Collections.Generic;
using Geurts.GameForge.Angels.Editor;
namespace Geurts.GameForge.Examples
{
    /// <summary>Pairs a scoped read-only asset preview with the owning tool's separately confirmed application.</summary>
    public static class GameAssetOrganization
    {
        /// <summary>Previews only explicitly selected game assets; never scans or moves the whole project.</summary>
        /// <param name="selectedPaths">Unity asset paths chosen by the user for this batch.</param>
        /// <returns>Rows retaining source hashes, GUIDs, risks and editable destinations.</returns>
        public static List<AngelsAssetMove> Preview(IEnumerable<string> selectedPaths) => AngelsAssetMoves.Preview(selectedPaths);
        /// <summary>Rechecks a human-reviewed preview and opens the existing cancel-default confirmation.</summary>
        /// <param name="reviewed">Original rows with deliberate selections, destinations and path-reference review.</param>
        /// <returns>Actual completed, cancelled or partial result; never assume rollback or background retries.</returns>
        public static string ApplyReviewed(IReadOnlyList<AngelsAssetMove> reviewed) => AngelsAssetMoves.Apply(reviewed);
    }
}
```

The paired [recipe test](../Tools~/Examples/GameIntegrationRecipeTests.cs) is imported with the same owner test assembly in a disposable Unity 6000.6.3f1 project. Its exact executable case is `Geurts.GameForge.Examples.Tests.AngelsIntegrationRecipeTests.ReviewedOrganizationPreservesGuidAndCancellation`. Release validation records candidate Git pins, compiled source fingerprint, test results and acceptance limits in [AIUsabilityValidation.json](AIUsabilityValidation.json). Read that evidence when validating a release, not as mandatory onboarding.

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.angels",
  "packageVersion": "0.9.4",
  "dependencies": {
    "com.geurts.gameforge.god": "0.35.0",
    "com.unity.modules.audio": "1.0.0",
    "com.unity.modules.unitywebrequest": "1.0.0",
    "com.unity.modules.unitywebrequestaudio": "1.0.0"
  }
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->

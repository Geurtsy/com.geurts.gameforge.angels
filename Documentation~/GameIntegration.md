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

### Reproduce the recipe test (maintainers)

Complete the [account-free Steamworks.NET prerequisite](https://github.com/Geurtsy/GeurtsGameForge_Commandments/blob/main/GeurtsTechniques/GeurtsSteamIntegrationTechnique.md#package-prerequisite-and-installation) as part of fixture project setup; native Steam remains off.

Use a disposable Unity 6000.6.3f1 project with God, this package's exact catalogue Git pin, licensed Odin Inspector/Quantum Console and Test Framework 1.8.0. Add `com.geurts.gameforge.angels` to the disposable manifest's `testables`. In an existing test folder under `Assets/_Project/Scripts/Testing/EditMode/`, import exactly [the recipe source](../Tools~/Examples/GameIntegrationRecipe.cs) and [its test](../Tools~/Examples/GameIntegrationRecipeTests.cs); create `Recipe.asmref` containing `{"reference":"Geurts.GameForge.Angels.Editor.Tests"}`. This targets the owner's Editor test assembly, with its actual references and player exclusion. Never overwrite existing scripts or import into a shipped assembly.

Run the installed `Unity.exe` with `-batchmode -nographics -disable-audio -projectPath <ShortFixtureRoot> -runTests -testPlatform EditMode -testFilter Geurts.GameForge.Examples.Tests.AngelsIntegrationRecipeTests.ReviewedOrganizationPreservesGuidAndCancellation -testResults <ShortFixtureRoot>/recipe-results.xml -logFile <ShortFixtureRoot>/recipe.log`. Omit `-quit`; require completed exit code 0 and the named non-skipped passing XML case. This recipe needs no separately authored scenes or project marker. Keep logs/temporary storage under the task's short root. Release-only fingerprints, Git pins and limits are in [AIUsabilityValidation.json](AIUsabilityValidation.json).


<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.angels",
  "packageVersion": "0.11.1",
  "dependencies": {
    "com.geurts.gameforge.god": "0.44.0",
    "com.unity.modules.audio": "1.0.0",
    "com.unity.modules.unitywebrequest": "1.0.0",
    "com.unity.modules.unitywebrequestaudio": "1.0.0"
  }
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->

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

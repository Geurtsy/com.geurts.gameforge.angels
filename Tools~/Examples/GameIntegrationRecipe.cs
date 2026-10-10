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

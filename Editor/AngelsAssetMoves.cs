// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Geurts.GameForge.God.Editor;
using Sirenix.OdinInspector;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Geurts.GameForge.Angels.Editor
{
    /// <summary>Immutable source identity with an explicitly editable destination reviewed in the owning tool.</summary>
    [Serializable]
    public sealed class AngelsAssetMove
    {
        [ReadOnly] public string Source;
        [OnValueChanged(nameof(DestinationChanged))] public string Destination;
        [ReadOnly] public string Guid;
        [ReadOnly, MultiLineProperty] public string Reason;
        [ReadOnly, MultiLineProperty] public string Risk;
        [ReadOnly] public string Outcome;
        [LabelText("Reviewed path references")] public bool PathReferencesReviewed;
        internal byte[] SourceHash, MetaHash;
        private void DestinationChanged() { PathReferencesReviewed = false; }
    }

    /// <summary>Scoped Unity asset moves. Preview never moves; apply rejects drift and reports partial outcomes without rollback.</summary>
    public static class AngelsAssetMoves
    {
        internal static Func<string, string, float, bool> CancelProgress;
        private static bool Progress(string source, string destination, float completed) => CancelProgress?.Invoke(source, destination, completed) ?? EditorUtility.DisplayCancelableProgressBar("Angels asset moves", source + " → " + destination, completed);
        private static readonly string[] GuidancePaths = { "GeurtsTechniques/GeurtsFolderStructureDefinition.json", "GeurtsTechniques/GeurtsFolderStructureTechnique.md", "GeurtsTechniqueManifest.md", "GeurtsTechniques/GeurtsForgeSetupContract.json" };
        private static byte[][] Guidance() => GuidancePaths.Select(CommandmentsIntegration.ReadLocalBytes).ToArray();
        private static bool SameGuidance(byte[][] expected) { var current = Guidance(); return Enumerable.Range(0, expected.Length).All(index => current[index].SequenceEqual(expected[index])); }
        private static readonly string[] _protected = { "Assets/Plugins", "Assets/_ThirdParty", "Assets/_Generated", "Assets/_Addressables", "Assets/TextMesh Pro", "Assets/Gizmos" };
        /// <summary>Previews only explicitly selected regular first-party assets. Unsupported assets remain visible as excluded rows.</summary>
        public static List<AngelsAssetMove> Preview(IEnumerable<string> selectedPaths)
        {
            string root = AngelsOperations.ProjectRoot;
            var folders = ForgeProjectLayout.Read(root);
            var result = new List<AngelsAssetMove>();
            var selected = (selectedPaths ?? throw new ArgumentNullException(nameof(selectedPaths))).Take(129).ToArray();
            if (selected.Length > 128) throw new InvalidOperationException("Preview at most 128 explicitly selected files per batch.");
            foreach (string path in selected.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(item => item, StringComparer.Ordinal))
            {
                var row = new AngelsAssetMove { Source = path, Guid = AssetDatabase.AssetPathToGUID(path), Outcome = "Not applied" };
                try
                {
                    ValidateSource(root, path);
                    string folder = SuggestedFolder(path);
                    if (folder == null || !folders.Contains(folder)) throw new InvalidOperationException("Asset type/domain is ambiguous. This release excludes it; use a separately reviewed supported workflow.");
                    row.Destination = folder + "/" + Path.GetFileName(path);
                    row.Reason = "Asset type maps to the Commandments folder purpose. Review or edit the destination before applying.";
                    row.Risk = "GUID references can be retained; arbitrary string loaders require your review. No folder deletion, renaming batch or rollback is provided.";
                    row.SourceHash = Hash(ForgeProjectPaths.SafePath(root, path)); row.MetaHash = Hash(ForgeProjectPaths.SafePath(root, path + ".meta"));
                    ValidateDestination(root, row, folders);
                }
                catch (Exception error) { row.Outcome = "Excluded: " + error.Message; row.Destination = ""; }
                result.Add(row);
            }
            return result;
        }
        /// <summary>Reviews the exact selected moves, rechecks guidance and every row, then uses Unity's asset API.</summary>
        public static string Apply(IReadOnlyList<AngelsAssetMove> preview)
        {
            AngelsOperations.RequireAvailable();
            var rows = preview.Where(item => item != null && !string.IsNullOrWhiteSpace(item.Destination)).ToArray();
            if (rows.Length == 0 || rows.Length > 128) throw new InvalidOperationException("No supported selected moves are ready to review.");
            if (rows.Any(item => !item.PathReferencesReviewed)) throw new InvalidOperationException("Review configured string/path loaders for each selected row before applying. Known unsupported special folders and integrations remain excluded.");
            string root = AngelsOperations.ProjectRoot;
            var folders = ForgeProjectLayout.Read(root);
            byte[][] guidance = Guidance();
            CheckBatch(root, rows, folders);
            string[] approved = rows.Select(Identity).ToArray();
            string plan = string.Join("\n", rows.Select(item => item.Source + " → " + item.Destination + " [" + item.Guid + "]"));
            if (!AngelsConfirmation.Confirm("Review selected asset moves", plan + "\n\nOnly these selected files will be moved through Unity. Review any string-based loaders. Earlier moves can remain after a failure or cancellation; no rollback or general Undo is promised."))
                return "Asset moves cancelled; no assets changed.";
            return AngelsOperations.Run(() =>
            {
                CheckBatch(root, rows, folders);
                if (!rows.Select(Identity).SequenceEqual(approved)) throw new InvalidOperationException("The selected plan changed during review. Generate a new preview.");
                if (!SameGuidance(guidance)) throw new InvalidOperationException("Guidance changed after review. Generate a new preview.");
                int completed = 0;
                try
                {
                    foreach (var row in rows)
                    {
                        if (!rows.Select(Identity).SequenceEqual(approved)) throw new InvalidOperationException("The selected plan changed during the batch.");
                        if (Progress(row.Source, row.Destination, (float)completed / rows.Length))
                            return "Cancelled after " + completed + " moves. Earlier moves remain; " + (rows.Length - completed) + " remaining. Generate a new preview.";
                        if (!SameGuidance(guidance)) throw new InvalidOperationException("Guidance changed during the batch.");
                        ValidateSource(root, row.Source); ValidateDestination(root, row, folders); CheckIdentity(root, row);
                        string error = AssetDatabase.MoveAsset(row.Source, row.Destination);
                        string actual = AssetDatabase.GUIDToAssetPath(row.Guid);
                        row.Outcome = string.IsNullOrEmpty(error) && actual == row.Destination ? "Moved: " + actual : "Failed; current GUID path: " + actual + "; " + error;
                        if (!string.IsNullOrEmpty(error) || actual != row.Destination || AssetDatabase.AssetPathToGUID(row.Destination) != row.Guid)
                            throw new IOException(row.Outcome);
                        completed++;
                    }
                    return "Verified " + completed + " asset moves with retained GUIDs. Review representative references and any configured string loaders before use.";
                }
                catch (Exception error) { throw new IOException("Asset moves stopped after " + completed + " completed; " + (rows.Length - completed) + " failed or remaining. Earlier moves remain. Generate a new preview. " + error.Message, error); }
                finally { EditorUtility.ClearProgressBar(); }
            });
        }
        private static string Identity(AngelsAssetMove row) => row.Source + "\0" + row.Destination + "\0" + row.Guid + "\0" + row.PathReferencesReviewed;
        private static void CheckBatch(string root, AngelsAssetMove[] rows, string[] folders)
        {
            if (rows.Select(item => item.Source).Distinct(StringComparer.OrdinalIgnoreCase).Count() != rows.Length || rows.Select(item => item.Destination).Distinct(StringComparer.OrdinalIgnoreCase).Count() != rows.Length)
                throw new InvalidOperationException("Duplicate or case-colliding source/destination in the selected batch.");
            if (rows.Any(item => rows.Any(other => string.Equals(item.Destination, other.Source, StringComparison.OrdinalIgnoreCase)))) throw new InvalidOperationException("Overlapping moves require a separate reviewed plan.");
            for (int index = 0; index < UnityEngine.SceneManagement.SceneManager.sceneCount; index++)
            {
                var scene = UnityEngine.SceneManagement.SceneManager.GetSceneAt(index);
                if (scene.isDirty || string.IsNullOrEmpty(scene.path)) throw new InvalidOperationException("Save or close dirty/untitled scenes before moving selected assets: " + scene.name);
            }
            foreach (var row in rows) { ValidateSource(root, row.Source); ValidateDestination(root, row, folders); CheckIdentity(root, row); }
        }
        private static void CheckIdentity(string root, AngelsAssetMove row)
        {
            if (row.SourceHash == null || row.MetaHash == null || AssetDatabase.AssetPathToGUID(row.Source) != row.Guid ||
                !Hash(ForgeProjectPaths.SafePath(root, row.Source)).SequenceEqual(row.SourceHash) || !Hash(ForgeProjectPaths.SafePath(root, row.Source + ".meta")).SequenceEqual(row.MetaHash))
                throw new IOException("Selected source/GUID/meta bytes changed. Generate a new preview: " + row.Source);
        }
        private static void ValidateSource(string root, string path)
        {
            string full = ForgeProjectPaths.SafePath(root, path);
            if (!path.StartsWith("Assets/", StringComparison.Ordinal) || !File.Exists(full) || AssetDatabase.IsValidFolder(path)) throw new InvalidOperationException("Select individual regular Unity asset files.");
            if (_protected.Any(folder => Within(path, folder)) || path.Split('/').Any(part => part == "Resources" || part == "StreamingAssets" || part == "Editor") ||
                path == BuildForgeSetup.BootScenePath || path == BuildForgeSetup.DevelopmentScenePath)
                throw new InvalidOperationException("Vendor, generated, special-folder or bootstrap assets are excluded: " + path);
            if (!AssetDatabase.IsOpenForEdit(path) || !AssetDatabase.IsOpenForEdit(path + ".meta") || (File.GetAttributes(full) & FileAttributes.ReadOnly) != 0 || (File.GetAttributes(full + ".meta") & FileAttributes.ReadOnly) != 0)
                throw new IOException("Make the selected asset and metadata writable first: " + path);
            if (AssetDatabase.LoadAllAssetsAtPath(path).Any(item => item && EditorUtility.IsDirty(item))) throw new InvalidOperationException("Save the selected asset's unsaved edits first: " + path);
            if (SuggestedFolder(path) == null) throw new InvalidOperationException("Scripts, scenes, asmdefs, shaders and unsupported/path-sensitive asset types are excluded.");
            var addressables = UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages().FirstOrDefault(item => item.name == "com.unity.addressables");
            if (addressables != null) throw new InvalidOperationException("Addressables is installed. This first release cannot certify its selected entry/path state, so asset moves are excluded until a supported scoped integration is available.");
        }
        private static void ValidateDestination(string root, AngelsAssetMove row, string[] folders)
        {
            string target = ForgeProjectPaths.SafePath(root, row.Destination);
            string folder = Path.GetDirectoryName(row.Destination)?.Replace('\\', '/');
            if (!folders.Contains(folder) || !folder.StartsWith("Assets/_Project/", StringComparison.Ordinal) || !AssetDatabase.IsValidFolder(folder))
                throw new InvalidOperationException("Choose an existing approved first-party destination folder. Create folders separately first.");
            string purpose = SuggestedFolder(row.Source);
            if (purpose == null || (folder != purpose && !folder.StartsWith(purpose + "/", StringComparison.Ordinal)))
                throw new InvalidOperationException("The destination purpose does not match this asset type: " + folder);
            if (Path.GetFileName(row.Source) != Path.GetFileName(row.Destination)) throw new InvalidOperationException("This release reorganizes selected files without renaming them.");
            if (string.Equals(row.Source, row.Destination, StringComparison.OrdinalIgnoreCase) || File.Exists(target) || Directory.Exists(target) || File.Exists(target + ".meta") || !string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(row.Destination)))
                throw new IOException("Destination is unchanged, case-only, occupied or colliding: " + row.Destination);
        }
        private static bool Within(string path, string folder) => path == folder || path.StartsWith(folder + "/", StringComparison.OrdinalIgnoreCase);
        private static string SuggestedFolder(string path)
        {
            Type type = AssetDatabase.GetMainAssetTypeAtPath(path);
            if (type == typeof(Material)) return "Assets/_Project/Materials";
            if (type == typeof(Texture2D)) return "Assets/_Project/Art/Textures";
            if (type == typeof(AudioClip)) return "Assets/_Project/Audio";
            if (type == typeof(AnimationClip) || type == typeof(RuntimeAnimatorController) || (type != null && typeof(RuntimeAnimatorController).IsAssignableFrom(type))) return "Assets/_Project/Art/Animations";
            if (type == typeof(GameObject) && Path.GetExtension(path).Equals(".prefab", StringComparison.OrdinalIgnoreCase)) return "Assets/_Project/Prefabs";
            return null;
        }
        private static byte[] Hash(string path) { if (new FileInfo(path).Length > 64 * 1024 * 1024) throw new IOException("A selected asset exceeds the 64 MiB review bound."); using (var input = File.OpenRead(path)) using (var hash = SHA256.Create()) return hash.ComputeHash(input); }
    }
}

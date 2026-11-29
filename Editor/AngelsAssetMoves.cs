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
        [Tooltip("Include this supported row in the reviewed move batch.")] public bool Selected = true;
        [ReadOnly] public string Source;
        [OnValueChanged(nameof(DestinationChanged))] public string Destination;
        [ReadOnly] public string Guid;
        [ReadOnly, MultiLineProperty] public string Reason;
        [ReadOnly, MultiLineProperty] public string Risk;
        [ReadOnly] public string Outcome;
        [LabelText("Reviewed path references")] public bool PathReferencesReviewed;
        internal byte[] SourceHash, MetaHash;
        internal bool ImportOnly;
        internal AngelsRenameRules RenameRules;
        internal AngelsCodexName CodexName;
        /// <summary>Requires fresh path-reference review whenever an authored destination changes.</summary>
        private void DestinationChanged() { PathReferencesReviewed = false; }
    }

    /// <summary>Scoped Unity asset moves. Preview never moves; apply rejects drift and reports partial outcomes without rollback.</summary>
    public static class AngelsAssetMoves
    {
        internal static Func<string, string, float, bool> CancelProgress;
        /// <summary>Displays cancelable move progress or delegates to the fixture's progress callback.</summary>
        /// <param name="source">The current Unity asset path.</param>
        /// <param name="destination">The reviewed target path.</param>
        /// <param name="completed">The completed fraction before this move.</param>
        /// <returns>Whether the caller cancelled the remaining moves.</returns>
        private static bool Progress(string source, string destination, float completed) => CancelProgress?.Invoke(source, destination, completed) ?? EditorUtility.DisplayCancelableProgressBar("Angels asset moves", source + " → " + destination, completed);
        private static readonly string[] _guidancePaths = { "GeurtsTechniques/GeurtsFolderStructureDefinition.json", "GeurtsTechniques/GeurtsFolderStructureTechnique.md", "GeurtsTechniques/GeurtsForgeSetupContract.json", "GeurtsTechniques/GeurtsForgeSetupTechnique.md" };
        /// <summary>Reads the move policy and active package registry bytes used to detect changed guidance.</summary>
        /// <returns>The deduplicated guidance in stable read order.</returns>
        private static byte[][] Guidance() => _guidancePaths.Concat(CommandmentsPackageRegistry.Read(AngelsOperations.ProjectRoot).SourcePaths)
            .Distinct(StringComparer.Ordinal).Select(CommandmentsIntegration.ReadLocalBytes).ToArray();
        /// <summary>Compares current document and registry bytes with the approved snapshot.</summary>
        /// <param name="expected">The captured guidance contents.</param>
        /// <returns>Whether every guidance entry remains identical and in the same order.</returns>
        private static bool SameGuidance(byte[][] expected) { var current = Guidance(); return current.Length == expected.Length && Enumerable.Range(0, expected.Length).All(index => current[index].SequenceEqual(expected[index])); }
        private static readonly string[] _protected = { "Assets/Plugins", "Assets/_ThirdParty", "Assets/_Generated", "Assets/_Addressables", "Assets/TextMesh Pro", "Assets/Gizmos" };
        private static readonly string[] _protectedSegments = { "Resources", "StreamingAssets", "Editor", "Plugins", "_ThirdParty", "_Generated", "_Addressables", "TextMesh Pro" };
        /// <summary>Checks protected roots and individual special-folder segments.</summary>
        /// <param name="path">The Unity-relative asset or folder path.</param>
        /// <returns>Whether the location is excluded from moves.</returns>
        internal static bool ProtectedLocation(string path) => _protected.Any(folder => Within(path, folder)) ||
            path.Split('/').Any(part => _protectedSegments.Contains(part, StringComparer.OrdinalIgnoreCase));
        /// <summary>Fingerprints the active move guidance for saved review identity.</summary>
        /// <returns>The full SHA-256 digest as hexadecimal text.</returns>
        internal static string GuidanceFingerprint() => FingerprintGuidance(includeNaming: false);
        /// <summary>Fingerprints move guidance and the active naming technique for reviewed organization.</summary>
        /// <returns>The full SHA-256 digest as hexadecimal text.</returns>
        internal static string FingerprintWithNaming() => FingerprintGuidance(includeNaming: true);

        /// <summary>Hashes the exact guidance bytes in their existing order without allocating a combined buffer.</summary>
        /// <param name="includeNaming">Whether to append the active naming technique to the move guidance.</param>
        /// <returns>The SHA-256 identity used to validate saved consent.</returns>
        private static string FingerprintGuidance(bool includeNaming)
        {
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            foreach (byte[] bytes in Guidance())
                hash.AppendData(bytes);
            if (includeNaming)
                hash.AppendData(CommandmentsIntegration.ReadLocalBytes("GeurtsTechniques/GeurtsNamingTechnique.md"));
            return BitConverter.ToString(hash.GetHashAndReset()).Replace("-", "");
        }
        /// <summary>Previews only explicitly selected regular first-party assets. Unsupported assets remain visible as excluded rows.</summary>
        /// <param name="selectedPaths">Caller-supplied IEnumerable&lt;string&gt; input selecting the selected paths for this operation.</param>
        /// <returns>The List&lt;AngelsAssetMove&gt; result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static List<AngelsAssetMove> Preview(IEnumerable<string> selectedPaths) => PreviewCore(selectedPaths, null, null);
        /// <summary>Previews an owner-supplied destination plan without modifying assets.</summary>
        /// <param name="destinations">The proposed destination keyed by Unity source path.</param>
        /// <param name="rules">Reviewed naming rules, or null for reorganisation only.</param>
        /// <param name="codex">Captured naming evidence keyed by source path, when applicable.</param>
        /// <returns>Preview rows with source identities and exclusion details.</returns>
        internal static List<AngelsAssetMove> PreviewImported(IReadOnlyDictionary<string, string> destinations, AngelsRenameRules rules, IReadOnlyDictionary<string, AngelsCodexName> codex = null) => PreviewCore(destinations.Keys, destinations, rules, codex);
        /// <summary>Validates bounded source and destination sets and captures each admissible source and metadata digest.</summary>
        /// <param name="selectedPaths">The explicit Unity source paths to review.</param>
        /// <param name="destinations">The owner-supplied destinations, or null to suggest folders.</param>
        /// <param name="rules">Reviewed naming rules, when applicable.</param>
        /// <param name="codex">Captured naming evidence for Codex-based plans.</param>
        /// <returns>The ordered preview with unsupported rows retained as exclusions.</returns>
        private static List<AngelsAssetMove> PreviewCore(IEnumerable<string> selectedPaths, IReadOnlyDictionary<string, string> destinations, AngelsRenameRules rules, IReadOnlyDictionary<string, AngelsCodexName> codex = null)
        {
            string root = AngelsOperations.ProjectRoot;
            var folders = ForgeProjectLayout.Read(root);
            var result = new List<AngelsAssetMove>();
            var selected = (selectedPaths ?? throw new ArgumentNullException(nameof(selectedPaths))).Take(129).ToArray();
            if (selected.Length > 128) throw new InvalidOperationException("Preview at most 128 explicitly selected files per batch.");
            foreach (string path in selected.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(item => item, StringComparer.Ordinal))
            {
                var row = new AngelsAssetMove { Source = path, Guid = AssetDatabase.AssetPathToGUID(path), Outcome = "Not applied", ImportOnly = destinations != null, RenameRules = rules?.Copy() };
                if (codex != null && codex.TryGetValue(path, out var name)) row.CodexName = name.Copy();
                try
                {
                    ValidateSource(root, path);
                    string folder = SuggestedFolder(path);
                    if (folder == null || !folders.Contains(folder)) throw new InvalidOperationException("Asset type/domain is ambiguous. This release excludes it; use a separately reviewed supported workflow.");
                    row.Destination = destinations != null ? destinations[path] : folder + "/" + Path.GetFileName(path);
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
        /// <param name="preview">Caller-supplied IReadOnlyList&lt;AngelsAssetMove&gt; input selecting the preview for this operation.</param>
        /// <returns>The string result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static string Apply(IReadOnlyList<AngelsAssetMove> preview) => ApplyCore(preview, true, null);
        // Only the import owner may reuse its saved, folder-scoped consent instead of per-batch review.
        /// <summary>Applies a reviewed owner plan using its current consent guard.</summary>
        /// <param name="preview">The exact preview rows approved by the owner.</param>
        /// <param name="requireConsent">The guard that must still authorize each move.</param>
        /// <returns>The completed move or cancellation report.</returns>
        internal static string ApplyImported(IReadOnlyList<AngelsAssetMove> preview, Action requireConsent) => ApplyCore(preview, false, requireConsent ?? throw new ArgumentNullException(nameof(requireConsent)));
        /// <summary>Validates a reviewed batch, moves confirmed assets through Unity and reports any partial result.</summary>
        /// <param name="preview">The rows produced by the owner's preview.</param>
        /// <param name="review">Whether to request an explicit selected-file confirmation.</param>
        /// <param name="requireConsent">The current owner guard for a previously reviewed workflow.</param>
        /// <returns>The verified completion or cancellation report.</returns>
        private static string ApplyCore(IReadOnlyList<AngelsAssetMove> preview, bool review, Action requireConsent)
        {
            AngelsOperations.RequireAvailable();
            if (preview == null) throw new ArgumentNullException(nameof(preview));
            if (review && preview.Any(row => row != null && row.ImportOnly)) throw new InvalidOperationException("Automatic import plans require their saved owner consent.");
            var rows = preview.Where(item => item != null && item.Selected && !string.IsNullOrWhiteSpace(item.Destination)).ToArray();
            if (rows.Length == 0 || rows.Length > 128) throw new InvalidOperationException("No supported selected moves are ready to review.");
            if (rows.Any(item => !item.PathReferencesReviewed)) throw new InvalidOperationException("Review configured string/path loaders for each selected row before applying. Known unsupported special folders and integrations remain excluded.");
            string root = AngelsOperations.ProjectRoot;
            var folders = ForgeProjectLayout.Read(root);
            byte[][] guidance = Guidance();
            requireConsent?.Invoke();
            CheckBatch(root, rows, folders);
            string[] approved = rows.Select(Identity).ToArray();
            string plan = string.Join("\n", rows.Select(item => item.Source + " → " + item.Destination + " [" + item.Guid + "]"));
            if (review && !AngelsConfirmation.Confirm("Review selected asset moves", plan + "\n\nOnly these selected files will be moved through Unity. Review any string-based loaders. Earlier moves can remain after a failure or cancellation; no rollback or general Undo is promised."))
                return "Asset moves cancelled; no assets changed.";
            return AngelsOperations.Run(() =>
            {
                CheckBatch(root, rows, folders);
                requireConsent?.Invoke();
                if (!rows.Select(Identity).SequenceEqual(approved)) throw new InvalidOperationException("The selected plan changed during review. Generate a new preview.");
                if (!SameGuidance(guidance)) throw new InvalidOperationException("Guidance changed after review. Generate a new preview.");
                int completed = 0;
                try
                {
                    foreach (var row in rows)
                    {
                        if (!rows.Select(Identity).SequenceEqual(approved)) throw new InvalidOperationException("The selected plan changed during the batch.");
                        requireConsent?.Invoke();
                        if (review && Progress(row.Source, row.Destination, (float)completed / rows.Length))
                            return "Cancelled after " + completed + " moves. Earlier moves remain; " + (rows.Length - completed) + " remaining. Generate a new preview.";
                        if (!SameGuidance(guidance)) throw new InvalidOperationException("Guidance changed during the batch.");
                        ValidateSource(root, row.Source); ValidateDestination(root, row, folders); CheckIdentity(root, row);
                        if (row.ImportOnly) AngelsAutoSort.MarkOwnedMove(row.Guid, row.Destination);
                        string error = AssetDatabase.MoveAsset(row.Source, row.Destination);
                        string actual = AssetDatabase.GUIDToAssetPath(row.Guid);
                        row.Outcome = string.IsNullOrEmpty(error) && actual == row.Destination ? "Moved: " + actual : "Failed; current GUID path: " + actual + "; " + error;
                        if (!string.IsNullOrEmpty(error) || actual != row.Destination || AssetDatabase.AssetPathToGUID(row.Destination) != row.Guid)
                            throw new IOException(row.Outcome);
                        if (row.ImportOnly && row.RenameRules?.Source == ANGELS_NAMING_SOURCE.CODEX)
                        {
                            try { AngelsAssetClassification.MatchPrefabRoot(row.Destination, Path.GetFileNameWithoutExtension(row.Destination)); }
                            catch (Exception rootError) { row.Outcome = "Moved; prefab root verification failed at " + actual + ": " + rootError.Message; throw; }
                        }
                        completed++;
                    }
                    return "Verified " + completed + " asset moves with retained GUIDs. Review representative references and any configured string loaders before use.";
                }
                catch (Exception error) { throw new IOException("Asset moves stopped after " + completed + " completed; " + (rows.Length - completed) + " failed or remaining. Earlier moves remain. Generate a new preview. " + error.Message, error); }
                finally { if (review) EditorUtility.ClearProgressBar(); }
            });
        }
        /// <summary>Captures the mutable plan fields whose drift invalidates approval.</summary>
        /// <param name="row">The planned move and its retained naming evidence.</param>
        /// <returns>A comparison key for the reviewed row.</returns>
        private static string Identity(AngelsAssetMove row) => row.Source + "\0" + row.Destination + "\0" + row.Guid + "\0" + row.PathReferencesReviewed + "\0" + row.Selected + "\0" + row.ImportOnly + "\0" + row.RenameRules?.Identity + "\0" + (row.CodexName == null ? "" : JsonUtility.ToJson(row.CodexName));
        /// <summary>Rejects conflicting paths, unsaved scenes and stale source or destination state before a batch starts.</summary>
        /// <param name="root">The active Unity project root.</param>
        /// <param name="rows">The selected move rows.</param>
        /// <param name="folders">The approved destination folder definitions.</param>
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
        /// <summary>Rejects a replaced asset, changed metadata or content drift after review.</summary>
        /// <param name="root">The active Unity project root.</param>
        /// <param name="row">The row carrying the reviewed GUID and file digests.</param>
        private static void CheckIdentity(string root, AngelsAssetMove row)
        {
            if (row.SourceHash == null || row.MetaHash == null || AssetDatabase.AssetPathToGUID(row.Source) != row.Guid ||
                !Hash(ForgeProjectPaths.SafePath(root, row.Source)).SequenceEqual(row.SourceHash) || !Hash(ForgeProjectPaths.SafePath(root, row.Source + ".meta")).SequenceEqual(row.MetaHash))
                throw new IOException("Selected source/GUID/meta bytes changed. Generate a new preview: " + row.Source);
        }
        /// <summary>Rejects unsupported, protected, dirty or non-writable sources before planning or moving.</summary>
        /// <param name="root">The active Unity project root.</param>
        /// <param name="path">The project's Unity-relative source path.</param>
        private static void ValidateSource(string root, string path)
        {
            string full = ForgeProjectPaths.SafePath(root, path);
            if (full.Length + 5 > 259) throw new IOException("Selected asset/meta path exceeds the 259-character limit: " + full);
            if (!path.StartsWith("Assets/", StringComparison.Ordinal) || !File.Exists(full) || AssetDatabase.IsValidFolder(path)) throw new InvalidOperationException("Select individual regular Unity asset files.");
            if (ProtectedLocation(path) ||
                path == BuildForgeSetup.BootScenePath || path == BuildForgeSetup.DevelopmentScenePath)
                throw new InvalidOperationException("Vendor, generated, special-folder or bootstrap assets are excluded: " + path);
            if (!AssetDatabase.IsOpenForEdit(path) || !AssetDatabase.IsOpenForEdit(path + ".meta") || (File.GetAttributes(full) & FileAttributes.ReadOnly) != 0 || (File.GetAttributes(full + ".meta") & FileAttributes.ReadOnly) != 0)
                throw new IOException("Make the selected asset and metadata writable first: " + path);
            // Unity cannot enumerate scene objects through LoadAllAssetsAtPath; inspect loaded state without opening scenes.
            if (path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase))
            {
                var loaded = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
                if (loaded.IsValid() && loaded.isDirty) throw new InvalidOperationException("Save the selected scene's unsaved edits first: " + path);
            }
            else if (AssetDatabase.LoadAllAssetsAtPath(path).Any(item => item && EditorUtility.IsDirty(item))) throw new InvalidOperationException("Save the selected asset's unsaved edits first: " + path);
            if (SuggestedFolder(path) == null) throw new InvalidOperationException("Scripts, code and assembly contracts are excluded.");
            var addressables = UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages().FirstOrDefault(item => item.name == "com.unity.addressables");
            if (addressables != null) throw new InvalidOperationException("Addressables is installed. This first release cannot certify its selected entry/path state, so asset moves are excluded until a supported scoped integration is available.");
        }
        /// <summary>Applies the active project move restrictions to a proposed naming source.</summary>
        /// <param name="path">The Unity source path under review.</param>
        internal static void ValidateNamingSource(string path) => ValidateSource(AngelsOperations.ProjectRoot, path);
        /// <summary>Rejects stale naming proof, unsuitable folders, excluded paths and occupied destinations.</summary>
        /// <param name="root">The active Unity project root.</param>
        /// <param name="row">The source and proposed destination under review.</param>
        /// <param name="folders">The approved destination folder definitions.</param>
        private static void ValidateDestination(string root, AngelsAssetMove row, string[] folders)
        {
            if (AngelsAutoSort.Ignored(row.Destination, AngelsAutoSort.ReadIgnores())) throw new InvalidOperationException("The destination is excluded by a saved ignored folder or asset. Choose an eligible destination or explicitly review the exclusion policy.");
            string target = ForgeProjectPaths.SafePath(root, row.Destination);
            if (target.Length + 5 > 259) throw new IOException("Destination asset/meta path exceeds the 259-character limit: " + target);
            string folder = Path.GetDirectoryName(row.Destination)?.Replace('\\', '/');
            bool sameImportFolder = row.ImportOnly && folder == Path.GetDirectoryName(row.Source)?.Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(folder) || (!sameImportFolder && (!folders.Contains(folder) || !folder.StartsWith("Assets/_Project/", StringComparison.Ordinal))))
                throw new InvalidOperationException("Choose an existing approved first-party destination folder. Create folders separately first.");
            string purpose = row.CodexName != null && !string.IsNullOrEmpty(row.CodexName.Name) ? AngelsAssetClassification.Folder(row.Source, row.CodexName.Name) : SuggestedFolder(row.Source);
            if (purpose == null || (!sameImportFolder && folder != purpose && !folder.StartsWith(purpose + "/", StringComparison.Ordinal)))
                throw new InvalidOperationException("The destination purpose does not match this asset type: " + folder);
            if (row.ImportOnly && row.RenameRules != null && Path.GetFileName(row.Source) != Path.GetFileName(row.Destination))
            {
                if (row.RenameRules.Source == ANGELS_NAMING_SOURCE.CODEX)
                {
                    if (row.CodexName == null || row.CodexName.Source != row.Source || row.CodexName.Guid != row.Guid ||
                        Path.GetFileName(row.Destination) != row.CodexName.Name + Path.GetExtension(row.Source))
                        throw new InvalidOperationException("The Codex naming plan changed or has no matching source evidence.");
                    row.CodexName.RequireCurrent(row.RenameRules);
                }
                else if (Path.GetFileName(row.Destination) != AngelsAssetNames.Suggest(row.Source, row.RenameRules) + Path.GetExtension(row.Source))
                        throw new InvalidOperationException("The imported naming plan changed. Review the naming policy again.");
            }
            else if (Path.GetFileName(row.Source) != Path.GetFileName(row.Destination)) throw new InvalidOperationException("Reviewed organization moves retain filenames; enable the separate automatic naming policy for new imports.");
            if (string.Equals(row.Source, row.Destination, StringComparison.OrdinalIgnoreCase) || File.Exists(target) || Directory.Exists(target) || File.Exists(target + ".meta") || !string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(row.Destination)))
                throw new IOException("Destination is unchanged, case-only, occupied or colliding: " + row.Destination);
        }
        /// <summary>Checks a folder boundary without matching neighboring names.</summary>
        /// <param name="path">The asset or folder path.</param>
        /// <param name="folder">The folder root used for comparison.</param>
        /// <returns>Whether the path matches the root or a descendant.</returns>
        private static bool Within(string path, string folder) => path == folder || path.StartsWith(folder + "/", StringComparison.OrdinalIgnoreCase);
        /// <summary>Maps a supported imported asset or classified format to its approved project domain.</summary>
        /// <param name="path">The Unity source asset path.</param>
        /// <returns>The recommended destination folder, or null for an unsupported asset.</returns>
        internal static string SuggestedFolder(string path)
        {
            Type type = AssetDatabase.GetMainAssetTypeAtPath(path);
            if (type == typeof(Material)) return "Assets/_Project/Materials";
            if (type == typeof(Texture2D) || type == typeof(Sprite)) return AssetImporter.GetAtPath(path) is TextureImporter texture && texture.textureType == TextureImporterType.Sprite ? "Assets/_Project/Art/Sprites" : "Assets/_Project/Art/Textures";
            if (type == typeof(AudioClip)) return "Assets/_Project/Audio";
            if (type == typeof(AnimationClip) || type == typeof(RuntimeAnimatorController) || (type != null && typeof(RuntimeAnimatorController).IsAssignableFrom(type))) return "Assets/_Project/Art/Animations";
            if (type == typeof(GameObject) && Path.GetExtension(path).Equals(".prefab", StringComparison.OrdinalIgnoreCase)) return "Assets/_Project/Prefabs";
            try { return AngelsAssetClassification.Folder(path); }
            catch (InvalidOperationException) { return null; }
        }
        /// <summary>Hashes every source byte through a stream, including large assets, without allocating a file-sized buffer.</summary>
        /// <param name="path">The validated regular source or metadata path.</param>
        /// <returns>The complete SHA-256 digest used to reject stale reviews.</returns>
        internal static byte[] Hash(string path)
        {
            using (var input = File.OpenRead(path))
            using (var hash = SHA256.Create()) return hash.ComputeHash(input);
        }
    }
}

// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using UnityEditor;
using UnityEngine;

namespace Geurts.GameForge.Angels.Editor
{
    /// <summary>Saved Editor-only import policy. Existing assets are baselined on explicit enablement, never reorganized automatically.</summary>
    [Serializable]
    public sealed class AngelsAutoSortSettings
    {
        [Tooltip("Automatically organize new imports only after the folder and path-reference consent are reviewed.")] public bool Enabled;
        [Tooltip("Existing first-party source folder below Assets. Assets itself and protected folders are not allowed.")] public string SourceFolder = "Assets/_Project";
        [Tooltip("Include new assets imported in ordinary children of the selected source folder.")] public bool IncludeSubfolders = true;
    }

    /// <summary>Read-only snapshot of the saved policy and import owner's actual state; obtaining it never scans or moves assets.</summary>
    public sealed class AngelsAutoSortStatus
    {
        public AngelsAutoSortSettings Settings { get; internal set; }
        public bool Active { get; internal set; }
        public bool Paused { get; internal set; }
        public int Pending { get; internal set; }
        public string Detail { get; internal set; }
        public string[] RecentResults { get; internal set; }
    }

    /// <summary>Opt-in, folder-scoped organization of newly imported assets using the same guarded move service as reviewed moves.</summary>
    /// <remarks>Help: use Angels' asset organization tool, choose an existing first-party folder, review string loaders, and enable.
    /// Missing/stale import history pauses the policy until an explicit enablement establishes a fresh baseline. No startup scan or rollback occurs.</remarks>
    public static class AngelsAutoSort
    {
        private const int HistoryLimit = 16384;
        private const int QueueLimit = 4096;
        private const string Policy = "1";
        private const string CacheRelative = "Library/GeurtsGameForge/AngelsAutoSort.json";
        private static BrickSettingsStore _store;
        private static AngelsAutoSortSettings _settings = new AngelsAutoSortSettings();
        private static Cache _cache;
        private static readonly HashSet<string> _known = new HashSet<string>(StringComparer.Ordinal);
        private static readonly HashSet<string> _pending = new HashSet<string>(StringComparer.Ordinal);
        private static readonly List<string> _results = new List<string>();
        private static bool _attached, _processing, _scheduled;
        private static string _pause, _detail = "Automatic sorting is off. Existing assets use the separate reviewed move tool.";
        private static double _nextAttempt;
        private static int _generation;
        public static event Action Changed;

        [Serializable]
        private sealed class Cache
        {
            public string PolicyVersion, SourceFolder, SourceGuid, Guidance;
            public bool IncludeSubfolders;
            public string[] Known, Pending, Results;
            public string PausedReason;
        }
        private sealed class Lifetime : IDisposable
        {
            private readonly int _generation;
            internal Lifetime(int generation) { _generation = generation; }
            public void Dispose() { if (_generation == AngelsAutoSort._generation) Detach(); }
        }

        private static BrickSettingsStore Store => _store ?? new BrickSettingsStore(Path.Combine(AngelsOperations.ProjectRoot, "ProjectSettings/GeurtsGameForge"));

        /// <summary>Reads saved configuration and retained status without discovering assets, importing, or changing files.</summary>
        /// <returns>A detached configuration and outcome snapshot.</returns>
        public static AngelsAutoSortStatus Inspect()
        {
            var saved = Store.Load<AngelsAutoSortSettings>(AngelsOperations.PackageId);
            return new AngelsAutoSortStatus { Settings = saved, Active = saved.Enabled && _attached && _pause == null,
                Paused = saved.Enabled && _pause != null, Pending = _pending.Count,
                Detail = !saved.Enabled ? "Automatic sorting is off. Existing assets use the separate reviewed move tool." : !_attached ? "Enable Angels in God to resume the saved import policy." : _detail,
                RecentResults = _results.ToArray() };
        }

        /// <summary>Reviews and saves an automatic import policy, baselining all existing assets after confirmation. Never moves existing content.</summary>
        /// <param name="sourceFolder">Exact existing first-party folder below Assets; not Assets or a protected location.</param>
        /// <param name="includeSubfolders">Whether ordinary descendants are included.</param>
        /// <param name="firstPartyConfirmed">Explicit acknowledgement that the selected scope contains project-owned content.</param>
        /// <param name="pathReferencesReviewed">Acknowledgement that path/string loaders tolerate new imported assets being moved.</param>
        /// <returns>True when saved; false when the cancel-default owner review is declined.</returns>
        public static bool Enable(string sourceFolder, bool includeSubfolders, bool firstPartyConfirmed, bool pathReferencesReviewed)
        {
            AngelsOperations.RequireAvailable();
            if (!firstPartyConfirmed || !pathReferencesReviewed) throw new InvalidOperationException("Confirm first-party ownership and review string/path loaders before enabling automatic sorting.");
            ValidateScope(sourceFolder);
            RequireAutoSortGuidance();
            RequireDestinations();
            string guidance = AngelsAssetMoves.GuidanceFingerprint();
            string folderGuid = AssetDatabase.AssetPathToGUID(sourceFolder);
            if (!AngelsConfirmation.Confirm("Enable automatic asset sorting", "Source: " + sourceFolder + (includeSubfolders ? " and ordinary subfolders" : " only") +
                "\n\nFuture new imports in this first-party scope will be moved automatically into existing Commandments type folders. Materials, textures/sprites, audio, animations/controllers and prefabs retain their filenames and GUIDs. Existing assets, reimports, explicit moves, vendor/generated/special folders and unsupported assets are excluded. Collisions are skipped, never renamed or overwritten.\n\nYou have reviewed string/path loaders for this scope. Saved consent resumes after reload while Angels is enabled. Missing history or changed guidance pauses sorting for a new review. Earlier moves remain after a failure; there is no rollback. Disable at any time in Angels.")) return false;
            return AngelsOperations.Run(() =>
            {
                ValidateScope(sourceFolder); RequireDestinations();
                if (AssetDatabase.AssetPathToGUID(sourceFolder) != folderGuid || AngelsAssetMoves.GuidanceFingerprint() != guidance)
                    throw new InvalidOperationException("The source folder or guidance changed during review. Review enablement again.");
                var baseline = AssetDatabase.FindAssets("", new[] { sourceFolder });
                if (baseline.Length > HistoryLimit) throw new InvalidOperationException("Choose a smaller source folder: automatic history supports at most " + HistoryLimit + " asset identities.");
                foreach (string guid in baseline) ForgeProjectPaths.SafePath(AngelsOperations.ProjectRoot, AssetDatabase.GUIDToAssetPath(guid));
                var settings = new AngelsAutoSortSettings { Enabled = true, SourceFolder = sourceFolder, IncludeSubfolders = includeSubfolders };
                var cache = new Cache { PolicyVersion = Policy, SourceFolder = sourceFolder, SourceGuid = folderGuid, IncludeSubfolders = includeSubfolders,
                    Guidance = guidance, Known = baseline.Distinct(StringComparer.Ordinal).ToArray(), Pending = Array.Empty<string>(), Results = Array.Empty<string>() };
                WriteCache(cache);
                Store.Save(AngelsOperations.PackageId, settings);
                Unschedule(); _settings = settings; _cache = cache; _known.Clear(); _known.UnionWith(cache.Known); _pending.Clear(); _results.Clear(); _pause = null;
                _detail = "Automatic sorting enabled for " + sourceFolder + ". Existing assets were recorded and will stay in place. Waiting for new imports.";
                Notify(); return true;
            });
        }

        /// <summary>Turns off the saved policy and drops queued work. Already completed moves remain. Local guidance is not required to turn it off.</summary>
        public static void Disable()
        {
            var settings = Store.Load<AngelsAutoSortSettings>(AngelsOperations.PackageId); settings.Enabled = false;
            Store.Save(AngelsOperations.PackageId, settings);
            _settings = settings; _pending.Clear(); _pause = null; Unschedule();
            _detail = "Automatic sorting is off. Earlier completed moves remain."; Notify();
        }

        internal static IDisposable Attach(BrickSettingsStore store)
        {
            Detach(); _generation++; _store = store; _attached = true;
            ForgeLog.RegisterTopics("Angels");
            try
            {
                _settings = Store.Load<AngelsAutoSortSettings>(AngelsOperations.PackageId);
                if (!_settings.Enabled) return new Lifetime(_generation);
                string path = CachePath();
                if (!File.Exists(path) || new FileInfo(path).Length > 4 * 1024 * 1024) throw new IOException("Import history is missing or too large. Review and enable again to record existing assets.");
                _cache = JsonUtility.FromJson<Cache>(File.ReadAllText(path));
                if (_cache == null || _cache.PolicyVersion != Policy || _cache.SourceFolder != _settings.SourceFolder || _cache.IncludeSubfolders != _settings.IncludeSubfolders ||
                    _cache.Known == null || _cache.Pending == null || _cache.Known.Length > HistoryLimit || _cache.Pending.Length > QueueLimit ||
                    _cache.Known.Concat(_cache.Pending).Any(guid => !ValidGuid(guid)) || _cache.Pending.Except(_cache.Known).Any())
                    throw new IOException("Import history does not match the saved policy. Review and enable again.");
                _known.UnionWith(_cache.Known); _pending.UnionWith(_cache.Pending);
                _results.AddRange((_cache.Results ?? Array.Empty<string>()).Take(64));
                _pause = string.IsNullOrEmpty(_cache.PausedReason) ? null : _cache.PausedReason;
                _detail = _pause == null ? "Saved import policy resumed. Existing assets and reimports stay in place." : "Paused: " + _pause;
                if (_pause == null && _pending.Count > 0) Schedule();
            }
            catch (Exception error) { Pause(error.Message, false); }
            return new Lifetime(_generation);
        }

        private static void Detach()
        {
            Unschedule(); _attached = false; _store = null; _cache = null; _known.Clear(); _pending.Clear(); _results.Clear(); _pause = null;
        }

        internal static void OwnerStopping()
        {
            if (_attached && _settings.Enabled && !Store.Read(AngelsOperations.PackageId).enabled)
                Pause("Angels was disabled while automatic sorting was enabled. Review and enable again to record a fresh baseline for imports made while the owner was off.", true);
        }

        // Import callbacks record identities only. Unity moves wait until the Editor and owner are idle.
        internal static void ObserveImports(string[] imported, string[] moved)
        {
            if (!_attached || !_settings.Enabled || _cache == null || _pause != null) return;
            try
            {
                bool changed = false;
                var movedPaths = new HashSet<string>(moved ?? Array.Empty<string>(), StringComparer.OrdinalIgnoreCase);
                foreach (string path in movedPaths)
                {
                    string guid = AssetDatabase.AssetPathToGUID(path);
                    changed |= _pending.Remove(guid);
                    if (InScope(path) && ValidGuid(guid)) changed |= _known.Add(guid);
                }
                foreach (string path in imported ?? Array.Empty<string>())
                {
                    if (!InScope(path) || movedPaths.Contains(path) || AssetDatabase.IsValidFolder(path)) continue;
                    string guid = AssetDatabase.AssetPathToGUID(path);
                    if (!ValidGuid(guid) || !_known.Add(guid)) continue;
                    changed = true; _pending.Add(guid);
                }
                if (!changed) return;
                if (_known.Count > HistoryLimit || _pending.Count > QueueLimit) { Pause("Import history or queue limit exceeded. Choose a smaller folder and review enablement again.", true); return; }
                Persist(); if (_pending.Count > 0 && !_processing) Schedule(); Notify();
            }
            catch (Exception error) { Pause("Could not record new imports: " + error.Message, false); }
        }

        private static bool InScope(string path) => path != null && path.StartsWith(_settings.SourceFolder + "/", StringComparison.Ordinal) &&
            (_settings.IncludeSubfolders || path.LastIndexOf('/') == _settings.SourceFolder.Length);

        private static bool Organized(string path, string purpose) => path.StartsWith(purpose + "/", StringComparison.Ordinal) ||
            path.StartsWith("Assets/_Project/UI/", StringComparison.Ordinal) || path.StartsWith("Assets/_Project/VFX/", StringComparison.Ordinal) ||
            path.StartsWith("Assets/_Project/Testing/", StringComparison.Ordinal) || path.StartsWith("Assets/_Project/Art/Concept/", StringComparison.Ordinal);

        internal static void ProcessPending()
        {
            if (!_attached || !_settings.Enabled || _cache == null || _pause != null || _processing || _pending.Count == 0) { Unschedule(); return; }
            string unavailable = AngelsOperations.UnavailableReason;
            if (unavailable != null) { _detail = "Waiting: " + unavailable + " Pending new imports: " + _pending.Count + "."; return; }
            _processing = true;
            try
            {
                RequireConsent();
                var paths = _pending.Select(AssetDatabase.GUIDToAssetPath).Where(path => !string.IsNullOrEmpty(path)).OrderBy(path => path, StringComparer.Ordinal).ToArray();
                var collisions = paths.Where(InScope).Where(path => !AngelsAssetMoves.ProtectedLocation(path))
                    .Select(path => new { Path = path, Folder = AngelsAssetMoves.SuggestedFolder(path) }).Where(item => item.Folder != null)
                    .GroupBy(item => item.Folder + "/" + Path.GetFileName(item.Path), StringComparer.OrdinalIgnoreCase).Where(group => group.Count() > 1)
                    .SelectMany(group => group.Select(item => item.Path)).ToHashSet(StringComparer.OrdinalIgnoreCase);
                string[] batch = _pending.OrderBy(guid => AssetDatabase.GUIDToAssetPath(guid), StringComparer.Ordinal).Take(32).ToArray();
                var candidates = new List<string>();
                foreach (string guid in batch)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    string skip = null;
                    if (!InScope(path)) skip = "no longer in the approved source scope";
                    else if (AngelsAssetMoves.ProtectedLocation(path)) skip = "protected vendor/generated/special location";
                    else
                    {
                        string purpose = AngelsAssetMoves.SuggestedFolder(path);
                        if (purpose == null) skip = "unsupported or ambiguous asset type";
                        else if (Organized(path, purpose)) skip = "already in its type or authored domain folder";
                        else if (collisions.Contains(path)) skip = "new imports collide at the same destination";
                    }
                    if (skip != null) Record("Skipped " + (string.IsNullOrEmpty(path) ? guid : path) + ": " + skip + ".");
                    else candidates.Add(path);
                }
                var rows = AngelsAssetMoves.Preview(candidates);
                foreach (var row in rows)
                    if (string.IsNullOrEmpty(row.Destination)) Record("Skipped " + row.Source + ": " + row.Outcome);
                    else row.PathReferencesReviewed = true; // This exact import scope has saved, reviewed path-loader consent.
                var ready = rows.Where(row => !string.IsNullOrEmpty(row.Destination)).ToArray();
                try
                {
                    if (ready.Length > 0) AngelsAssetMoves.ApplyImported(ready, RequireConsent);
                }
                finally
                {
                    foreach (var row in ready) Record(row.Source + " → " + row.Destination + ": " + row.Outcome);
                    foreach (string guid in batch) _pending.Remove(guid);
                    Persist();
                }
                _detail = "New-import batch checked. " + ready.Count(row => AssetDatabase.GUIDToAssetPath(row.Guid) == row.Destination) + " moved; " + _pending.Count + " pending. See recent results for exclusions.";
            }
            catch (Exception error) { Pause("Automatic sorting stopped: " + error.Message + " Earlier completed moves remain. Review and enable again to resume.", true); }
            finally { _processing = false; if (_pending.Count == 0 || _pause != null) Unschedule(); Notify(); }
        }

        private static void RequireConsent()
        {
            if (!_attached || !_settings.Enabled || _pause != null || _cache == null) throw new InvalidOperationException("Automatic sorting is no longer approved.");
            var saved = Store.Load<AngelsAutoSortSettings>(AngelsOperations.PackageId);
            if (!saved.Enabled || saved.SourceFolder != _settings.SourceFolder || saved.IncludeSubfolders != _settings.IncludeSubfolders)
                throw new InvalidOperationException("Saved import settings changed. Review enablement again.");
            ValidateScope(_settings.SourceFolder);
            RequireAutoSortGuidance();
            if (AssetDatabase.AssetPathToGUID(_settings.SourceFolder) != _cache.SourceGuid || AngelsAssetMoves.GuidanceFingerprint() != _cache.Guidance)
                throw new InvalidOperationException("The source identity or local guidance changed. Review enablement again.");
            var foundation = CommandmentsIntegration.InspectLocalFoundation();
            if (!foundation.Ready) throw new InvalidOperationException(foundation.Reason);
        }

        internal static void ValidateScope(string path)
        {
            string full = ForgeProjectPaths.SafePath(AngelsOperations.ProjectRoot, path);
            if (full.Length + 5 > 259 || !path.StartsWith("Assets/", StringComparison.Ordinal) || !AssetDatabase.IsValidFolder(path) || !Directory.Exists(full) || AngelsAssetMoves.ProtectedLocation(path))
                throw new InvalidOperationException("Choose an existing first-party folder below Assets, outside protected locations, with room for its metadata within 259 characters.");
            if (new[] { "Assets/_Project/Testing", "Assets/_Project/Scenes", "Assets/_Project/Scripts" }.Any(folder => path == folder || path.StartsWith(folder + "/", StringComparison.Ordinal)))
                throw new InvalidOperationException("Choose a content/import folder rather than a scene, script or testing owner.");
        }

        private static void RequireDestinations()
        {
            string[] folders = ForgeProjectLayout.Read(AngelsOperations.ProjectRoot);
            foreach (string folder in new[] { "Assets/_Project/Materials", "Assets/_Project/Art/Textures", "Assets/_Project/Art/Sprites", "Assets/_Project/Audio", "Assets/_Project/Art/Animations", "Assets/_Project/Prefabs" })
                if (!folders.Contains(folder) || !AssetDatabase.IsValidFolder(folder)) throw new InvalidOperationException("Create the approved project folders in Angels before enabling sorting. Missing: " + folder);
        }

        private static void RequireAutoSortGuidance()
        {
            string text = CommandmentsIntegration.ReadLocalDocument("GeurtsTechniques/GeurtsForgeSetupTechnique.md");
            var version = Regex.Match(text, @"(?m)^\*\*Version:\*\* (?<value>\d+\.\d+\.\d+)\r?$");
            if (!version.Success || !Version.TryParse(version.Groups["value"].Value, out var parsed) || parsed < new Version(1, 1, 0))
                throw new InvalidOperationException("Update local Commandments to 0.48.0 or newer: automatic import sorting requires Forge Setup technique 1.1.0.");
        }

        private static bool ValidGuid(string guid) => guid != null && guid.Length == 32 && guid.All(character => (character >= '0' && character <= '9') || (character >= 'a' && character <= 'f'));
        private static string CachePath()
        {
            string path = ForgeProjectPaths.RequireRegularTarget(AngelsOperations.ProjectRoot, CacheRelative, false);
            if (path.Length + 37 > 259) throw new IOException("Automatic sorting cache path is too long: " + path);
            return path;
        }
        private static void WriteCache(Cache cache)
        {
            string path = CachePath(); Directory.CreateDirectory(Path.GetDirectoryName(path)); CachePath();
            // This disposable history is validated on reload; interrupted/malformed writes pause instead of rebuilding a baseline.
            byte[] bytes = new System.Text.UTF8Encoding(false).GetBytes(JsonUtility.ToJson(cache));
            using (var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
            { stream.Write(bytes, 0, bytes.Length); stream.Flush(true); }
        }
        private static void Persist()
        {
            if (_cache == null) return;
            _cache.Known = _known.OrderBy(guid => guid, StringComparer.Ordinal).ToArray(); _cache.Pending = _pending.OrderBy(guid => guid, StringComparer.Ordinal).ToArray();
            _cache.Results = _results.ToArray(); _cache.PausedReason = _pause; WriteCache(_cache);
        }
        private static void Record(string result) { _results.Insert(0, result); if (_results.Count > 64) _results.RemoveAt(64); }
        private static void Pause(string reason, bool persist)
        {
            _pause = reason; _detail = "Paused: " + reason; Unschedule(); Record(_detail);
            if (persist) try { Persist(); } catch (Exception error) { _detail += " Import history could not be saved: " + error.Message; }
            if (ForgeLog.CaptureAvailable) ForgeLog.Error(_detail, FORGE_AUDIENCE.DEVELOPER, null, "Angels"); Notify();
        }
        private static void Notify()
        {
            foreach (Action callback in Changed?.GetInvocationList() ?? Array.Empty<Delegate>())
                try { callback(); } catch (Exception error) { _detail = "Auto-sort status listener failed: " + error.Message; }
        }
        private static void Schedule() { if (_scheduled) return; _scheduled = true; _nextAttempt = EditorApplication.timeSinceStartup + 0.25; EditorApplication.update += Tick; }
        private static void Unschedule() { EditorApplication.update -= Tick; _scheduled = false; }
        private static void Tick() { if (EditorApplication.timeSinceStartup < _nextAttempt) return; _nextAttempt = EditorApplication.timeSinceStartup + 1; ProcessPending(); }
    }

    // Static Unity callback owns no independent lifetime; Angels' running lifecycle admits or ignores each event.
    internal sealed class AngelsAutoSortPostprocessor : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom) => AngelsAutoSort.ObserveImports(imported, moved);
    }
}

// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using UnityEditor;
using UnityEngine;

namespace Geurts.GameForge.Angels.Editor
{
    /// <summary>Saved Editor-only import policy. Existing assets are baselined on explicit enablement, never reorganized automatically.</summary>
    [Serializable]
    public sealed class AngelsAutoSortSettings : IValidatedBrickSettings
    {
        [Tooltip("Automatically organize new imports only after the folder and path-reference consent are reviewed.")] public bool Enabled;
        [Tooltip("Existing first-party source folder below Assets. Assets itself and protected folders are not allowed.")] public string SourceFolder = "Assets/_Project";
        [Tooltip("Include new assets imported in ordinary children of the selected source folder.")] public bool IncludeSubfolders = true;
        [Tooltip("Automatically name future imports after a separate category/name-reference review.")] public bool RenameEnabled;
        [Tooltip("Reviewed naming category and semantic choices for the shared source scope.")] public AngelsRenameRules RenameRules = new AngelsRenameRules();
        [Tooltip("Ignored folder and asset GUIDs; exclusions follow Unity moves.")] public string[] IgnoredGuids = Array.Empty<string>();
        /// <summary>Checks saved policy shape and bounded exclusions without scanning assets, contacting Codex or changing consent.</summary>
        /// <returns>An unsupported policy reason, or null for a structurally supported saved policy.</returns>
        public string ValidateSettings() => IgnoredGuids == null || IgnoredGuids.Length > 4096 || IgnoredGuids.Any(guid => !Regex.IsMatch(guid ?? "", "^[a-fA-F0-9]{32}$")) ? "IgnoredGuids must contain at most 4096 valid Unity GUIDs." :
            RenameRules == null ? "RenameRules must be a supported naming policy object." :
            (Enabled || RenameEnabled) && (string.IsNullOrWhiteSpace(SourceFolder) || !SourceFolder.StartsWith("Assets/", StringComparison.Ordinal) || SourceFolder.Contains("\\") || SourceFolder.Split('/').Any(part => part.Length == 0 || part == "." || part == "..")) ? "Enabled import policies require an ordinary folder below Assets." :
            (RenameRules.CodexContext ?? "").Length > 2000 ? "CodexContext exceeds the supported 2000-character bound." : null;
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
        private const string Policy = "4";
        private static readonly Dictionary<string, string> _ownedMoves = new Dictionary<string, string>(StringComparer.Ordinal);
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
        private static int _progressTotal, _progressCompleted;
        internal static AngelsAssetProgress ImportProgress => new AngelsAssetProgress { Running = _pending.Count > 0 && _pause == null, Paused = _pending.Count > 0 && _pause != null, Pending = _pending.Count, Total = _progressTotal, Completed = _progressCompleted, Detail = _detail };
        private static readonly Dictionary<string, AngelsCodexName> _codexNames = new Dictionary<string, AngelsCodexName>(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> _codexSkips = new Dictionary<string, string>(StringComparer.Ordinal);
        private static Task<AngelsCodexReply> _codexTask;
        private static AngelsCodexInput _codexInput;
        private static CancellationTokenSource _codexCancellation;
        public static event Action Changed;

        /// <summary>Stores the validated import baseline, pending work and observable outcomes for reload.</summary>
        [Serializable]
        private sealed class Cache
        {
            public string PolicyVersion, SourceFolder, SourceGuid, Guidance, ProjectContextHash;
            public bool IncludeSubfolders;
            public bool SortingEnabled;
            public string NamingPolicy;
            public string[] Known, Pending, Results;
            public string PausedReason;
            public string CodexInFlight;
            public AngelsCodexName[] CodexNames;
        }
        /// <summary>Releases only the currently attached Angels owner generation.</summary>
        private sealed class Lifetime : IDisposable
        {
            private readonly int _generation;
            /// <summary>Captures the generation that owns this lifetime.</summary>
            internal Lifetime(int generation) { _generation = generation; }
            /// <summary>Detaches the owner when this lifetime still identifies the current generation.</summary>
            public void Dispose() { if (_generation == AngelsAutoSort._generation) Detach(); }
        }

        private static BrickSettingsStore Store => _store ?? new BrickSettingsStore(Path.Combine(AngelsOperations.ProjectRoot, "ProjectSettings/GeurtsGameForge"));

        /// <summary>Reads saved configuration and retained status without discovering assets, importing, or changing files.</summary>
        /// <returns>A detached configuration and outcome snapshot.</returns>
        public static AngelsAutoSortStatus Inspect()
        {
            var state = InspectPipeline();
            state.Active &= state.Settings.Enabled; state.Paused &= state.Settings.Enabled;
            if (!state.Settings.Enabled) state.Detail = "Automatic sorting is off. Separately enabled renaming retains its own status.";
            return state;
        }
        /// <summary>Reports the saved policy, running state, pending count and recent results.</summary>
        internal static AngelsAutoSortStatus InspectPipeline()
        {
            var saved = Store.Load<AngelsAutoSortSettings>(AngelsOperations.PackageId);
            return new AngelsAutoSortStatus { Settings = saved, Active = AnyEnabled(saved) && _attached && _pause == null,
                Paused = AnyEnabled(saved) && _pause != null, Pending = _pending.Count,
                Detail = !AnyEnabled(saved) ? "Automatic sorting is off. Existing assets use the separate reviewed move tool." : !_attached ? "Enable Angels in God to resume the saved import policy." : _detail,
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
            var settings = Store.Load<AngelsAutoSortSettings>(AngelsOperations.PackageId);
            settings.Enabled = true; settings.SourceFolder = sourceFolder; settings.IncludeSubfolders = includeSubfolders;
            return EnablePolicy(settings, firstPartyConfirmed, pathReferencesReviewed);
        }

        /// <summary>Reviews and enables sorting and Codex naming together for future imports and incoming moves.</summary>
        /// <param name="sourceFolder">Existing first-party folder below Assets.</param>
        /// <param name="includeSubfolders">Whether ordinary descendants are included.</param>
        /// <param name="rules">Reviewed Codex connection and optional naming notes.</param>
        /// <param name="firstPartyConfirmed">Owner acknowledgement excluding vendor content.</param>
        /// <param name="referencesReviewed">Acknowledgement of string/name/path contracts.</param>
        /// <returns>True after accepted review and saving; false when cancelled.</returns>
        public static bool EnableOrganization(string sourceFolder, bool includeSubfolders, AngelsRenameRules rules, bool firstPartyConfirmed, bool referencesReviewed)
        {
            if (rules == null || rules.Source != ANGELS_NAMING_SOURCE.CODEX) throw new ArgumentException("Combined organization requires Codex naming rules.", nameof(rules));
            var settings = Store.Load<AngelsAutoSortSettings>(AngelsOperations.PackageId);
            settings.Enabled = settings.RenameEnabled = true; settings.RenameRules = rules.Copy();
            settings.SourceFolder = sourceFolder; settings.IncludeSubfolders = includeSubfolders;
            return EnablePolicy(settings, firstPartyConfirmed, referencesReviewed);
        }

        /// <summary>Pauses automatic imports before a separately reviewed current-assets batch.</summary>
        internal static void PauseForCurrentBatch()
        {
            if (_attached && AnyEnabled(_settings)) Pause("Current-assets batch requested. Automatic imports require a fresh review afterwards.", true);
        }
        /// <summary>Reads the saved excluded asset and folder GUIDs from the owning settings store.</summary>
        internal static string[] ReadIgnores() => Store.Load<AngelsAutoSortSettings>(AngelsOperations.PackageId).IgnoredGuids ?? Array.Empty<string>();
        /// <summary>Validates and saves GUID exclusions, then pauses any enabled policy for fresh review.</summary>
        internal static void SaveIgnores(string[] guids)
        {
            AngelsOperations.RequireAvailable();
            if (AngelsAssetBatch.Running) throw new InvalidOperationException("Cancel the current asset batch before editing exclusions.");
            if (guids == null || guids.Length > 4096 || guids.Any(guid => !ValidGuid(guid))) throw new ArgumentException("Choose at most 4096 project folders or assets.");
            var settings = Store.Load<AngelsAutoSortSettings>(AngelsOperations.PackageId);
            settings.IgnoredGuids = guids.Distinct().OrderBy(guid => guid, StringComparer.Ordinal).ToArray(); Store.Save(AngelsOperations.PackageId, settings); _settings = settings;
            if (_attached && AnyEnabled(settings)) Pause("Ignore list changed. Review automatic enablement again with these exclusions.", true);
            Notify();
        }
        /// <summary>Checks the current saved exclusion list for the supplied asset path.</summary>
        internal static bool Ignored(string path) => Ignored(path, ReadIgnores());
        /// <summary>Resolves excluded GUIDs and matches an exact asset or a descendant of an excluded folder.</summary>
        internal static bool Ignored(string path, string[] guids) => (guids ?? Array.Empty<string>()).Select(AssetDatabase.GUIDToAssetPath).Where(p => !string.IsNullOrEmpty(p)).Any(p => path == p || AssetDatabase.IsValidFolder(p) && path.StartsWith(p + "/", StringComparison.OrdinalIgnoreCase));

        /// <summary>Reviews and saves naming for future imports using the shared source scope.</summary>
        internal static bool EnableRenaming(string sourceFolder, bool includeSubfolders, AngelsRenameRules rules, bool firstPartyConfirmed, bool referencesReviewed)
        {
            var settings = Store.Load<AngelsAutoSortSettings>(AngelsOperations.PackageId);
            settings.RenameEnabled = true; settings.RenameRules = (rules ?? throw new ArgumentNullException(nameof(rules))).Copy();
            settings.SourceFolder = sourceFolder; settings.IncludeSubfolders = includeSubfolders;
            return EnablePolicy(settings, firstPartyConfirmed, referencesReviewed);
        }
        /// <summary>Reports whether either automatic operation is enabled in these settings.</summary>
        private static bool AnyEnabled(AngelsAutoSortSettings settings) => settings.Enabled || settings.RenameEnabled;
        /// <summary>Builds the stable identity of the applicable naming rules and exclusions.</summary>
        private static string NamingPolicy(AngelsAutoSortSettings settings) => (settings.RenameEnabled ? "2|" + settings.RenameRules?.Identity : "") + "|ignores:" + string.Join(",", (settings.IgnoredGuids ?? Array.Empty<string>()).OrderBy(guid => guid, StringComparer.Ordinal));
        /// <summary>Checks whether restored history describes the same approved scope and policy.</summary>
        private static bool MatchesCache(AngelsAutoSortSettings settings) => _cache != null && _cache.PolicyVersion == Policy &&
            _cache.SourceFolder == settings.SourceFolder && _cache.IncludeSubfolders == settings.IncludeSubfolders &&
            _cache.SortingEnabled == settings.Enabled && _cache.NamingPolicy == NamingPolicy(settings);
        /// <summary>Reads the guidance fingerprint for the enabled import policy.</summary>
        private static string Fingerprint(AngelsAutoSortSettings settings) => settings.RenameEnabled ? AngelsAssetNames.GuidanceFingerprint() : AngelsAssetMoves.GuidanceFingerprint();
        /// <summary>Reviews the selected policy and records the current source identities before enabling future imports.</summary>
        private static bool EnablePolicy(AngelsAutoSortSettings settings, bool firstPartyConfirmed, bool referencesReviewed)
        {
            if (AngelsAssetBatch.Running) throw new InvalidOperationException("Finish or cancel the current-assets batch before enabling automatic imports.");
            AngelsOperations.RequireAvailable();
            if (!firstPartyConfirmed || !referencesReviewed) throw new InvalidOperationException("Confirm first-party ownership and review string/name/path loaders before enabling automatic imports.");
            string sourceFolder = settings.SourceFolder; bool includeSubfolders = settings.IncludeSubfolders;
            ValidateScope(sourceFolder); RequireAutoSortGuidance();
            if (settings.Enabled) RequireDestinations();
            if (settings.RenameEnabled) { settings.RenameRules.Validate(); AngelsAssetNames.RequireGuidance(settings.RenameRules.Source == ANGELS_NAMING_SOURCE.CODEX); }
            string guidance = Fingerprint(settings), folderGuid = AssetDatabase.AssetPathToGUID(sourceFolder);
            string namingPolicy = NamingPolicy(settings);
            var projectContext = settings.RenameEnabled && settings.RenameRules.Source == ANGELS_NAMING_SOURCE.CODEX ? AngelsCodexProjectContext.Capture() : null;
            string effects = settings.Enabled ? "SORTING: new supported imports move into existing Commandments type folders. Correct type/domain placements remain. " : "Sorting is off; assets retain their folders. ";
            effects += !settings.RenameEnabled ? "Renaming is off; filenames remain unchanged. " : settings.RenameRules.Source == ANGELS_NAMING_SOURCE.CODEX ?
                "RENAMING: Codex chooses Type, Category and Description for eligible incoming assets and automatically applies concrete suggestions. " :
                "RENAMING: supported new imports use TYPE_" + settings.RenameRules.Category + "_Description, deriving Description from their filename. Image purpose: " + settings.RenameRules.Images + "; audio purpose: " + settings.RenameRules.Audio + ". Compliant names remain. Prefabs and ambiguous/unsupported names stay unchanged. ";
            if (settings.RenameEnabled && settings.RenameRules.Source == ANGELS_NAMING_SOURCE.CODEX)
                effects += "\nCODEX NAMING chooses Type, Category and Description for every eligible first-party non-code asset, including images and audio. Automatically apply the best estimate; uncertain identity is labelled Estimated in results. " +
                    "Codex: " + settings.RenameRules.CodexExecutable + "\nNaming context sent with each preview: " + settings.RenameRules.CodexContext +
                    "\nEach eligible asset sends bounded metadata and, when available, one image preview (at most 512 pixels per side), original filename, compatible registered types, bounded asset evidence and this context through your existing Codex sign-in. This uses account usage and sends that content to the service. " +
                    "\nPROJECT CONTEXT is sent with each eligible preview: " + projectContext.Status.Detail +
                    "\nShared Commandments files:\n" + string.Join("\n", projectContext.Commandments.Select(document => document.Path)) +
                    "\nShared design files:\n" + string.Join("\n", projectContext.GameDesign.Select(document => document.Path)) +
                    "\nThis includes the complete primary GDD and project design manifest plus applicable GameUse Commandments. No supporting-document or whole-project scan. Document changes invalidate this consent and pending names. Images, audio and all eligible first-party non-code assets are included. Animations are not played. At most 128 pending imports, one asset at a time, 120-second Codex timeout, no automatic retry or local naming fallback. Model suggestions can still be mistaken. " +
                    (settings.RenameRules.AnalyseAudio ? "\n" + AngelsAudioAnalysis.Sharing : "\nAudio uses filename/clip metadata only; actual sound is not sent.");
            if (!AngelsConfirmation.Confirm("Review automatic asset imports", "Source: " + sourceFolder + (includeSubfolders ? " and ordinary subfolders" : " only") +
                "\n\n" + effects + "\n\nThese settings share one source scope and baseline. Prefab filename changes also save the matching authored root name through Unity. Scripts and vendor files remain preserved. Changing either option replaces that baseline and drops pending work. Future new imports and user moves entering the approved folder are eligible, including moved folder descendants. Assets already present at enablement are not scanned for catch-up; reimports and vendor/generated/special content are preserved. GUIDs are retained. Renaming resolves occupied names with the documented optional _VersionNumber (_0, _1, _2 and onward); reorganising alone reports collisions. Existing files are never overwritten.\n\nYou reviewed string/name/path lookups and external naming contracts for this scope. Saved consent resumes after reload while Angels is enabled. Missing history or changed guidance pauses for review. Earlier changes remain after a failure; no rollback is provided. Disable either option at any time.")) return false;
            return AngelsOperations.Run(() =>
            {
                ValidateScope(sourceFolder); if (settings.Enabled) RequireDestinations();
                if (settings.RenameEnabled) settings.RenameRules.Validate();
                if (AssetDatabase.AssetPathToGUID(sourceFolder) != folderGuid || Fingerprint(settings) != guidance || NamingPolicy(settings) != namingPolicy)
                    throw new InvalidOperationException("The source folder, naming rules or guidance changed during review. Review enablement again.");
                if (projectContext != null && AngelsCodexProjectContext.Capture().Identity != projectContext.Identity)
                    throw new InvalidOperationException("Commandments or the primary game-design context changed during review. Review enablement again.");
                var baseline = AssetDatabase.FindAssets("", new[] { sourceFolder });
                if (baseline.Length > HistoryLimit) throw new InvalidOperationException("Choose a smaller source folder: automatic history supports at most " + HistoryLimit + " asset identities.");
                foreach (string guid in baseline) ForgeProjectPaths.SafePath(AngelsOperations.ProjectRoot, AssetDatabase.GUIDToAssetPath(guid));
                var cache = new Cache { PolicyVersion = Policy, SourceFolder = sourceFolder, SourceGuid = folderGuid, IncludeSubfolders = includeSubfolders,
                    Guidance = guidance, ProjectContextHash = projectContext?.Identity, SortingEnabled = settings.Enabled, NamingPolicy = namingPolicy, Known = baseline.Distinct(StringComparer.Ordinal).ToArray(), Pending = Array.Empty<string>(), Results = Array.Empty<string>() };
                StopCodex(); WriteCache(cache); Store.Save(AngelsOperations.PackageId, settings);
                Unschedule(); _settings = settings; _cache = cache; _known.Clear(); _known.UnionWith(cache.Known); _pending.Clear(); _results.Clear(); _pause = null;
                _detail = "Automatic imports enabled for " + sourceFolder + ". Sort: " + settings.Enabled + "; rename: " + settings.RenameEnabled + ". Existing assets were recorded and will stay unchanged. Waiting for new imports.";
                Notify(); return true;
            });
        }

        /// <summary>Turns off the saved policy and drops queued work. Already completed moves remain. Local guidance is not required to turn it off.</summary>
        public static void Disable()
        {
            DisableOption(false);
        }
        /// <summary>Disables automatic naming through the shared policy and discards pending imports.</summary>
        internal static void DisableRenaming() => DisableOption(true);
        /// <summary>Disables one automatic operation and reconciles the retained policy and history.</summary>
        private static void DisableOption(bool rename)
        {
            if (_processing || AngelsOperations.Busy) throw new InvalidOperationException("Wait for the current Angels operation before disabling automatic imports.");
            var settings = Store.Load<AngelsAutoSortSettings>(AngelsOperations.PackageId);
            bool previousPolicyMatches = MatchesCache(settings);
            string previousGuidance = null;
            if (_cache != null && AnyEnabled(settings))
            {
                try { previousGuidance = Fingerprint(settings); }
                catch (Exception error) { _pause = "Local guidance is unavailable. Review enablement again: " + error.Message; }
            }
            if (rename) settings.RenameEnabled = false; else settings.Enabled = false;
            Store.Save(AngelsOperations.PackageId, settings);
            _settings = settings; _pending.Clear(); Unschedule(); StopCodex();
            // Narrowing an existing consent cannot authorize new content. Preserve a prior pause until a fresh review.
            if (!AnyEnabled(settings)) _pause = null;
            if (_cache != null)
            {
                if (AnyEnabled(settings))
                {
                    if (!previousPolicyMatches || previousGuidance != _cache.Guidance) _pause = "Saved policy or guidance changed. Review enablement again before remaining automatic work resumes.";
                    else { _cache.Guidance = Fingerprint(settings); _cache.NamingPolicy = NamingPolicy(settings); _cache.SortingEnabled = settings.Enabled; }
                }
                Persist();
            }
            _detail = _pause != null ? "Paused: " + _pause : "Sort: " + settings.Enabled + "; rename: " + settings.RenameEnabled + ". Queued work dropped; earlier changes remain."; Notify();
        }

        /// <summary>Restores bounded import history and defers pending work for the current lifecycle owner.</summary>
        internal static IDisposable Attach(BrickSettingsStore store)
        {
            Detach(); AngelsCodexNaming.StartLifetime(); _generation++; _store = store; _attached = true;
            AssemblyReloadEvents.beforeAssemblyReload += BeforeAssemblyReload;
            EditorApplication.quitting += BeforeAssemblyReload;
            ForgeLog.RegisterTopics("Angels");
            try
            {
                _settings = Store.Load<AngelsAutoSortSettings>(AngelsOperations.PackageId);
                if (!AnyEnabled(_settings)) return new Lifetime(_generation);
                string path = CachePath();
                if (!File.Exists(path) || new FileInfo(path).Length > 4 * 1024 * 1024) throw new IOException("Import history is missing or too large. Review and enable again to record existing assets.");
                _cache = JsonUtility.FromJson<Cache>(File.ReadAllText(path));
                if (!MatchesCache(_settings) || _cache.Known == null || _cache.Pending == null || _cache.Known.Length > HistoryLimit || _cache.Pending.Length > QueueLimit ||
                    _cache.Known.Concat(_cache.Pending).Any(guid => !ValidGuid(guid)) || _cache.Pending.Except(_cache.Known).Any())
                    throw new IOException("Import history does not match the saved policy. Review and enable again.");
                _known.UnionWith(_cache.Known); _pending.UnionWith(_cache.Pending); _progressCompleted = 0; _progressTotal = _pending.Count;
                var codex = _cache.CodexNames ?? Array.Empty<AngelsCodexName>();
                if (UsesCodex && (_cache.ProjectContextHash == null || !Regex.IsMatch(_cache.ProjectContextHash, @"^[A-F0-9]{64}$") || codex.Any(name => name?.ProjectContextHash != _cache.ProjectContextHash)))
                    throw new IOException("Saved Codex naming lacks the reviewed project-context evidence. Review enablement again.");
                if (codex.Length > AngelsCodexNaming.PendingLimit || codex.Any(name => name == null || !ValidGuid(name.Guid) || !_pending.Contains(name.Guid) ||
                    name.Source == null || name.Source.Length > 259 || name.Name?.Length > 134 || name.Reason?.Length > 240 ||
                    name.VisualSource?.Length > 259 || !string.IsNullOrEmpty(name.VisualSource) &&
                    (!Regex.IsMatch(name.VisualHash ?? "", "^[A-F0-9]{64}$") || !Regex.IsMatch(name.VisualMetaHash ?? "", "^[A-F0-9]{64}$")) ||
                    !Regex.IsMatch(name.SourceHash ?? "", "^[A-F0-9]{64}$") || !Regex.IsMatch(name.MetaHash ?? "", "^[A-F0-9]{64}$") ||
                    name.RulesHash != AngelsCodexNaming.TextHash(_settings.RenameRules?.Identity ?? "")) || codex.Select(name => name.Guid).Distinct().Count() != codex.Length)
                    throw new IOException("Codex naming history is malformed or mismatched. Review enablement again.");
                foreach (var name in codex) _codexNames.Add(name.Guid, name);
                _results.AddRange((_cache.Results ?? Array.Empty<string>()).Take(64));
                _pause = string.IsNullOrEmpty(_cache.PausedReason) ? null : _cache.PausedReason;
                if (!string.IsNullOrEmpty(_cache.CodexInFlight))
                    _pause = "A Codex request was interrupted by reload or shutdown. Review enablement again; it will not be resent automatically.";
                _detail = _pause == null ? "Saved import policy resumed. Existing assets and reimports stay in place." : "Paused: " + _pause;
                if (_pause == null && _pending.Count > 0) Schedule();
            }
            catch (Exception error) { Pause(error.Message, false); }
            return new Lifetime(_generation);
        }

        /// <summary>Unsubscribes the owner and releases transient import and Codex state.</summary>
        private static void Detach()
        {
            AssemblyReloadEvents.beforeAssemblyReload -= BeforeAssemblyReload;
            EditorApplication.quitting -= BeforeAssemblyReload;
            AngelsAssetBatch.Cancel(); Unschedule(); StopCodex(); AngelsCodexNaming.StopLifetime(); _attached = false; _store = null; _cache = null; _known.Clear(); _pending.Clear(); _ownedMoves.Clear(); _results.Clear(); _pause = null;
        }
        /// <summary>Stops the active naming session without discarding recorded interruption evidence.</summary>
        private static void BeforeAssemblyReload() { AngelsCodexNaming.StopLifetime(); StopCodex(false); }
        /// <summary>Cancels an active request and optionally clears its pending naming results.</summary>
        private static void StopCodex(bool clear = true)
        {
            _codexCancellation?.Cancel(); _codexCancellation?.Dispose(); _codexCancellation = null;
            _codexTask = null; _codexInput = null;
            if (clear) { _codexNames.Clear(); _codexSkips.Clear(); if (_cache != null) _cache.CodexInFlight = ""; }
        }

        /// <summary>Pauses a saved policy when the owner is disabled so later imports cannot be mistaken for new work.</summary>
        internal static void OwnerStopping()
        {
            if (_attached && AnyEnabled(_settings) && !Store.Read(AngelsOperations.PackageId).enabled)
                Pause("Angels was disabled while automatic sorting was enabled. Review and enable again to record a fresh baseline for imports made while the owner was off.", true);
        }

        // Import callbacks record identities only. Unity moves wait until the Editor and owner are idle.
        /// <summary>Records move and import identities and schedules eligible work outside the callback.</summary>
        internal static void ObserveImports(string[] imported, string[] moved, string[] movedFrom = null)
        {
            if (!_attached || !AnyEnabled(_settings) || _cache == null || _pause != null) return;
            try
            {
                bool changed = false;
                var movedPaths = moved?.Length > 0 ? new HashSet<string>(moved, StringComparer.OrdinalIgnoreCase) : null;
                for (int index = 0; index < (moved?.Length ?? 0); index++)
                {
                    string path = moved[index], previous = index < (movedFrom?.Length ?? 0) ? movedFrom[index] : null;
                    if (AssetDatabase.IsValidFolder(path))
                    {
                        // Observe scoped descendants even for internal/protected moves: record their identities,
                        // discard stale requests and prevent a later reimport from becoming a new paid request.
                        if (!InScope(path) && !InScope(previous)) continue;
                        var descendants = AssetDatabase.FindAssets("", new[] { path });
                        if (descendants.Length > HistoryLimit) throw new IOException("The moved folder exceeds bounded import history; review a smaller batch.");
                        foreach (string child in descendants.Select(AssetDatabase.GUIDToAssetPath))
                            if (!AssetDatabase.IsValidFolder(child)) changed |= ObserveMovedFile(child, previous == null ? null : previous + child.Substring(path.Length));
                    }
                    else changed |= ObserveMovedFile(path, previous);
                }
                foreach (string path in imported ?? Array.Empty<string>())
                {
                    if (!InScope(path) || movedPaths?.Contains(path) == true || Ignored(path, _settings.IgnoredGuids) || AssetDatabase.IsValidFolder(path)) continue;
                    string guid = AssetDatabase.AssetPathToGUID(path);
                    if (!ValidGuid(guid) || !_known.Add(guid)) continue;
                    changed = true; _pending.Add(guid);
                }
                if (!changed) return;
                if (_progressCompleted == _progressTotal) _progressCompleted = 0;
                _progressTotal = _progressCompleted + _pending.Count;
                if (_known.Count > HistoryLimit || _pending.Count > QueueLimit || UsesCodex && _pending.Count > AngelsCodexNaming.PendingLimit)
                { Pause("Import history or queue limit exceeded (Codex supports 128 pending imports). Choose smaller import batches and review enablement again.", true); return; }
                Persist(); if (_pending.Count > 0 && !_processing) Schedule(); Notify();
            }
            catch (Exception error) { Pause("Could not record new imports: " + error.Message, false); }
        }

        /// <summary>Records the destination of an Angels move so its import callback cannot queue duplicate work.</summary>
        internal static void MarkOwnedMove(string guid, string destination) { if (_attached && _pause == null && AnyEnabled(_settings)) _ownedMoves[guid] = destination; }
        /// <summary>Reconciles one moved asset with pending work, source scope and an active naming request.</summary>
        private static bool ObserveMovedFile(string path, string previous)
        {
            string guid = AssetDatabase.AssetPathToGUID(path);
            if (!ValidGuid(guid)) return false;
            bool owned = _ownedMoves.TryGetValue(guid, out string expected) && expected == path;
            if (owned) _ownedMoves.Remove(guid);
            bool changed = _pending.Remove(guid);
            _codexNames.Remove(guid); _codexSkips.Remove(guid);
            if (_codexInput?.Evidence.Guid == guid)
            {
                StopCodex(false); _cache.CodexInFlight = "";
                Pause("An asset moved while its Codex request was active. Review enablement before any new inference; no automatic retry occurs.", true);
                return true;
            }
            if (!InScope(path)) return changed;
            changed |= _known.Add(guid);
            if (!owned && !_processing && !Ignored(path, _settings.IgnoredGuids) && !InScope(previous) && !AngelsAssetMoves.ProtectedLocation(path) && (previous == null || !AngelsAssetMoves.ProtectedLocation(previous)))
                changed |= _pending.Add(guid);
            return changed;
        }

        /// <summary>Checks the approved folder boundary and optional descendant scope without building a prefix string.</summary>
        private static bool InScope(string path)
        {
            string folder = _settings.SourceFolder;
            return path != null && folder != null && path.Length > folder.Length && path[folder.Length] == '/' &&
                path.StartsWith(folder, StringComparison.Ordinal) && (_settings.IncludeSubfolders || path.LastIndexOf('/') == folder.Length);
        }

        /// <summary>Recognizes the type destination and existing authored domains that retain their assets.</summary>
        internal static bool Organized(string path, string purpose) => path.StartsWith(purpose + "/", StringComparison.Ordinal) ||
            path.StartsWith("Assets/_Project/UI/", StringComparison.Ordinal) || path.StartsWith("Assets/_Project/VFX/", StringComparison.Ordinal) ||
            path.StartsWith("Assets/_Project/Testing/", StringComparison.Ordinal) || path.StartsWith("Assets/_Project/Art/Concept/", StringComparison.Ordinal);

        /// <summary>Plans the complete queue for collision detection and applies one bounded slice of eligible moves.</summary>
        internal static void ProcessPending()
        {
            if (!_attached || !AnyEnabled(_settings) || _cache == null || _pause != null || _processing || _pending.Count == 0) { Unschedule(); return; }
            if (AngelsAssetBatch.Running) return;
            string unavailable = AngelsOperations.UnavailableReason;
            if (unavailable != null) { _detail = "Waiting: " + unavailable + " Pending new imports: " + _pending.Count + "."; return; }
            _processing = true;
            try
            {
                RequireConsent();
                if (UsesCodex && ResolveCodex()) return;
                var plans = new Dictionary<string, string>(StringComparer.Ordinal);
                var skips = new Dictionary<string, string>(StringComparer.Ordinal);
                var namingSkips = new Dictionary<string, string>(StringComparer.Ordinal);
                var ordered = OrderedPendingPaths();
                foreach (var (guid, path) in ordered)
                {
                    if (string.IsNullOrEmpty(path)) { skips[guid] = "asset no longer exists"; continue; }
                    try
                    {
                        if (!InScope(path)) throw new InvalidOperationException("no longer in the approved source scope");
                        if (Ignored(path, _settings.IgnoredGuids)) throw new InvalidOperationException("explicit ignore list exclusion");
                        if (AngelsAssetMoves.ProtectedLocation(path)) throw new InvalidOperationException("protected vendor/generated/special location");
                        string purpose = AngelsAssetMoves.SuggestedFolder(path);
                        if (purpose == null) throw new InvalidOperationException("unsupported or ambiguous asset type");
                        string folder = _settings.Enabled && !Organized(path, purpose) ? purpose : Path.GetDirectoryName(path).Replace('\\', '/');
                        string name = Path.GetFileName(path);
                        if (_settings.RenameEnabled)
                        {
                            try
                            {
                                if (UsesCodex)
                                {
                                    string existing = AngelsAssetNames.ExistingName(path, _settings.RenameRules);
                                    if (existing != null) name = existing + Path.GetExtension(path);
                                    else if (_codexNames.TryGetValue(guid, out var suggestion))
                                    {
                                        suggestion.RequireCurrent(_settings.RenameRules);
                                        if (string.IsNullOrEmpty(suggestion.Name)) throw new InvalidOperationException("Codex skipped: " + suggestion.DisplayReason);
                                        name = suggestion.Name + Path.GetExtension(path);
                                        string classified = AngelsAssetClassification.Folder(path, suggestion.Name);
                                        if (_settings.Enabled && !Organized(path, classified)) folder = classified;
                                    }
                                    else throw new InvalidOperationException(_codexSkips.TryGetValue(guid, out string skip) ? skip : "No verified Codex suggestion is available.");
                                }
                                else name = AngelsAssetNames.Suggest(path, _settings.RenameRules) + Path.GetExtension(path);
                            }
                            catch (InvalidOperationException error) { namingSkips[guid] = error.Message; }
                        }
                        string target = folder + "/" + name;
                        if (UsesCodex && _codexNames.TryGetValue(guid, out var allocated)) target = AngelsNamingDestination.Allocate(path, folder, allocated, plans.Values);
                        if (target == path) throw new InvalidOperationException("already in its type or authored domain folder; name retained");
                        plans[path] = target;
                    }
                    catch (InvalidOperationException error) { skips[guid] = error.Message; }
                }
                var collisions = plans.GroupBy(pair => pair.Value, StringComparer.OrdinalIgnoreCase).Where(group => group.Count() > 1)
                    .SelectMany(group => group.Select(pair => pair.Key)).ToHashSet(StringComparer.OrdinalIgnoreCase);
                int batchSize = Math.Min(ordered.Length, 32);
                var candidates = new Dictionary<string, string>(StringComparer.Ordinal);
                var settled = new List<string>(Math.Min(ordered.Length, batchSize + collisions.Count));
                // Settle every known collision together so later slices cannot select a winner.
                for (int index = 0; index < ordered.Length; index++)
                {
                    var (guid, path) = ordered[index];
                    bool collision = collisions.Contains(path);
                    if (index >= batchSize && !collision) continue;
                    settled.Add(guid);
                    if (namingSkips.TryGetValue(guid, out string namingReason)) Record("Naming skipped " + path + ": " + namingReason);
                    if (skips.TryGetValue(guid, out string reason)) Record("Skipped " + (string.IsNullOrEmpty(path) ? guid : path) + ": " + reason + ".");
                    else if (collision) Record("Skipped " + path + ": new imports collide at the same destination.");
                    else candidates[path] = plans[path];
                }
                var proofs = _codexNames.Values.ToDictionary(name => name.Source, name => name, StringComparer.Ordinal);
                var rows = AngelsAssetMoves.PreviewImported(candidates, _settings.RenameEnabled ? _settings.RenameRules : null, proofs);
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
                    foreach (string guid in settled)
                    {
                        if (_pending.Remove(guid)) _progressCompleted++;
                        _codexNames.Remove(guid); _codexSkips.Remove(guid);
                    }
                    Persist();
                }
                _detail = "New-import batch checked. " + ready.Count(row => AssetDatabase.GUIDToAssetPath(row.Guid) == row.Destination) + " organized/renamed; " + _pending.Count + " pending. See recent results for exclusions.";
            }
            catch (Exception error) { Pause("Automatic imports stopped: " + error.Message + " Earlier completed moves remain. Review and enable again to resume.", true); }
            finally { _processing = false; if (_pending.Count == 0 || _pause != null) Unschedule(); Notify(); }
        }

        private static bool UsesCodex => _settings.RenameEnabled && _settings.RenameRules?.Source == ANGELS_NAMING_SOURCE.CODEX;

        /// <summary>Resolves current GUID paths once and preserves ordinal processing order for this planning pass.</summary>
        private static (string Guid, string Path)[] OrderedPendingPaths() => _pending
            .Select(guid => (Guid: guid, Path: AssetDatabase.GUIDToAssetPath(guid)))
            .OrderBy(item => item.Path, StringComparer.Ordinal).ToArray();

        // Resolve the complete bounded pending set before any move, so colliding suggestions cannot choose a winner across batches.
        /// <summary>Completes or starts one reviewed naming request before any pending move can run.</summary>
        private static bool ResolveCodex()
        {
            if (_pending.Count > AngelsCodexNaming.PendingLimit) throw new IOException("Codex supports at most 128 pending imports. Review enablement before importing a smaller batch.");
            if (_codexTask != null)
            {
                if (!_codexTask.IsCompleted) { if (!string.IsNullOrEmpty(_codexInput?.Stage)) _detail = _codexInput.Stage; return true; }
                var result = AngelsCodexNaming.Complete(_codexInput, _codexTask.GetAwaiter().GetResult(), _settings.RenameRules);
                if (_pending.Contains(result.Guid))
                {
                    _codexNames[result.Guid] = result;
                    Record((string.IsNullOrEmpty(result.Name) ? "Codex skipped " : "Codex suggested " + result.Name + " for ") + result.Source + ": " + result.DisplayReason);
                }
                _cache.CodexInFlight = ""; _codexTask = null; _codexInput = null; _codexCancellation.Dispose(); _codexCancellation = null; Persist();
            }
            foreach (var (guid, path) in OrderedPendingPaths())
            {
                if (_codexNames.ContainsKey(guid) || _codexSkips.ContainsKey(guid)) continue;
                AngelsCodexInput input;
                try
                {
                    if (string.IsNullOrEmpty(path) || Ignored(path, _settings.IgnoredGuids) || !InScope(path) || AngelsAssetMoves.ProtectedLocation(path)) continue;
                    AngelsAssetClassification.Types(path);
                    input = AngelsCodexNaming.Prepare(path, _settings.RenameRules);
                }
                catch (InvalidOperationException error) { _codexSkips[guid] = error.Message; continue; }
                RequireConsent(); _cache.CodexInFlight = guid; Persist();
                _codexInput = input; _codexCancellation = new CancellationTokenSource();
                _codexTask = AngelsCodexNaming.RequestAsync(input, _codexCancellation.Token);
                _detail = "Asking Codex about " + Path.GetFileName(path) + ". " + _pending.Count + " new imports pending; no assets change until naming checks finish.";
                return true;
            }
            return false;
        }

        /// <summary>Revalidates the saved policy, scope, guidance and current context before automatic actions.</summary>
        private static void RequireConsent()
        {
            if (!_attached || !AnyEnabled(_settings) || _pause != null || _cache == null) throw new InvalidOperationException("Automatic sorting is no longer approved.");
            var saved = Store.Load<AngelsAutoSortSettings>(AngelsOperations.PackageId);
            if (saved.Enabled != _settings.Enabled || saved.RenameEnabled != _settings.RenameEnabled || NamingPolicy(saved) != NamingPolicy(_settings) || saved.SourceFolder != _settings.SourceFolder || saved.IncludeSubfolders != _settings.IncludeSubfolders)
                throw new InvalidOperationException("Saved import settings changed. Review enablement again.");
            ValidateScope(_settings.SourceFolder);
            RequireAutoSortGuidance();
            if (_settings.RenameEnabled) { _settings.RenameRules.Validate(); AngelsAssetNames.RequireGuidance(UsesCodex); }
            // Do not repeatedly reload large documents while the child runs. Recheck before every request,
            // after inference and immediately before moves; no stale result can be applied.
            if (UsesCodex && (_codexTask == null || _codexTask.IsCompleted) && AngelsCodexProjectContext.Capture().Identity != _cache.ProjectContextHash)
                throw new InvalidOperationException("Commandments or game-design context changed. Review enablement again before applying pending names.");
            if (AssetDatabase.AssetPathToGUID(_settings.SourceFolder) != _cache.SourceGuid || Fingerprint(_settings) != _cache.Guidance)
                throw new InvalidOperationException("The source identity or local guidance changed. Review enablement again.");
            var foundation = CommandmentsIntegration.InspectLocalFoundation();
            if (!foundation.Ready) throw new InvalidOperationException(foundation.Reason);
        }

        /// <summary>Validates an existing regular first-party source folder below Assets.</summary>
        internal static void ValidateScope(string path)
        {
            string full = ForgeProjectPaths.SafePath(AngelsOperations.ProjectRoot, path);
            if (full.Length + 5 > 259 || !path.StartsWith("Assets/", StringComparison.Ordinal) || !AssetDatabase.IsValidFolder(path) || !Directory.Exists(full) || AngelsAssetMoves.ProtectedLocation(path))
                throw new InvalidOperationException("Choose an existing first-party folder below Assets, outside protected locations, with room for its metadata within 259 characters.");
            if (new[] { "Assets/_Project/Testing", "Assets/_Project/Scenes", "Assets/_Project/Scripts" }.Any(folder => path == folder || path.StartsWith(folder + "/", StringComparison.Ordinal)))
                throw new InvalidOperationException("Choose a content/import folder rather than a scene, script or testing owner.");
        }

        /// <summary>Checks that the required destination folders already exist.</summary>
        private static void RequireDestinations()
        {
            string[] folders = ForgeProjectLayout.Read(AngelsOperations.ProjectRoot);
            foreach (string folder in new[] { "Assets/_Project/Materials", "Assets/_Project/Art/Textures", "Assets/_Project/Art/Sprites", "Assets/_Project/Audio", "Assets/_Project/Art/Animations", "Assets/_Project/Prefabs" })
                if (!folders.Contains(folder) || !AssetDatabase.IsValidFolder(folder)) throw new InvalidOperationException("Create the approved project folders in Angels before enabling sorting. Missing: " + folder);
        }

        /// <summary>Requires the current authoritative guidance that covers automatic imports.</summary>
        private static void RequireAutoSortGuidance()
        {
            string text = CommandmentsIntegration.ReadLocalDocument("GeurtsTechniques/GeurtsForgeSetupTechnique.md");
            var version = Regex.Match(text, @"(?m)^\*\*Version:\*\* (?<value>\d+\.\d+\.\d+)\r?$");
            if (!version.Success || !Version.TryParse(version.Groups["value"].Value, out var parsed) || parsed < new Version(1, 7, 0))
                throw new InvalidOperationException("Update local Commandments to 0.57.0 or newer: imports and incoming moves require Forge Setup technique 1.7.0.");
        }

        /// <summary>Checks the exact lowercase hexadecimal format of a Unity asset GUID.</summary>
        private static bool ValidGuid(string guid) => guid != null && guid.Length == 32 && guid.All(character => (character >= '0' && character <= '9') || (character >= 'a' && character <= 'f'));
        /// <summary>Resolves the local import history target within the approved project and path limit.</summary>
        private static string CachePath()
        {
            string path = ForgeProjectPaths.RequireRegularTarget(AngelsOperations.ProjectRoot, CacheRelative, false);
            if (path.Length + 37 > 259) throw new IOException("Automatic sorting cache path is too long: " + path);
            return path;
        }
        /// <summary>Writes the validated local history and flushes the recorded state to disk.</summary>
        private static void WriteCache(Cache cache)
        {
            string path = CachePath(); Directory.CreateDirectory(Path.GetDirectoryName(path)); CachePath();
            // This disposable history is validated on reload; interrupted/malformed writes pause instead of rebuilding a baseline.
            byte[] bytes = new System.Text.UTF8Encoding(false).GetBytes(JsonUtility.ToJson(cache));
            using (var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
            { stream.Write(bytes, 0, bytes.Length); stream.Flush(true); }
        }
        /// <summary>Copies the current bounded import state into the saved history.</summary>
        private static void Persist()
        {
            if (_cache == null) return;
            _cache.Known = _known.OrderBy(guid => guid, StringComparer.Ordinal).ToArray(); _cache.Pending = _pending.OrderBy(guid => guid, StringComparer.Ordinal).ToArray();
            _cache.CodexNames = _codexNames.Values.Select(name => name.Copy()).ToArray();
            _cache.Results = _results.ToArray(); _cache.PausedReason = _pause; WriteCache(_cache);
        }
        /// <summary>Adds a recent outcome and keeps the visible history within its limit.</summary>
        private static void Record(string result) { _results.Insert(0, result); if (_results.Count > 64) _results.RemoveAt(64); }
        /// <summary>Stops scheduled work, records the reason and retains existing interruption evidence.</summary>
        private static void Pause(string reason, bool persist)
        {
            _pause = reason; _detail = "Paused: " + reason; Unschedule(); StopCodex(false); Record(_detail);
            if (persist) try { Persist(); } catch (Exception error) { _detail += " Import history could not be saved: " + error.Message; }
            if (ForgeLog.CaptureAvailable) ForgeLog.Error(_detail, FORGE_AUDIENCE.DEVELOPER, null, "Angels"); Notify();
        }
        /// <summary>Delivers status changes independently and records a failing listener.</summary>
        private static void Notify()
        {
            foreach (Action callback in Changed?.GetInvocationList() ?? Array.Empty<Delegate>())
                try { callback(); } catch (Exception error) { _detail = "Auto-sort status listener failed: " + error.Message; }
        }
        /// <summary>Subscribes once to deferred Editor work for pending imports.</summary>
        private static void Schedule() { if (_scheduled) return; _scheduled = true; _nextAttempt = EditorApplication.timeSinceStartup + 0.25; EditorApplication.update += Tick; }
        /// <summary>Stops the deferred update subscription when import work cannot continue.</summary>
        private static void Unschedule() { EditorApplication.update -= Tick; _scheduled = false; }
        /// <summary>Runs the next pending import attempt after the scheduled interval.</summary>
        private static void Tick() { if (EditorApplication.timeSinceStartup < _nextAttempt) return; _nextAttempt = EditorApplication.timeSinceStartup + 1; ProcessPending(); }
    }

    // Static Unity callback owns no independent lifetime; Angels' running lifecycle admits or ignores each event.
    /// <summary>Forwards Unity import and move batches to the attached Angels owner.</summary>
    internal sealed class AngelsAutoSortPostprocessor : AssetPostprocessor
    {
        /// <summary>Passes imported and moved asset paths to the identity recorder.</summary>
        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom) => AngelsAutoSort.ObserveImports(imported, moved, movedFrom);
    }
}

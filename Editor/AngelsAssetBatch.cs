// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using UnityEditor;

namespace Geurts.GameForge.Angels.Editor
{
    /// <summary>Measured outcomes of an explicitly requested current-assets batch.</summary>
    public sealed class AngelsAssetProgress
    {
        public bool Running { get; internal set; }
        public bool Paused { get; internal set; }
        public int Pending { get; internal set; }
        public int Total { get; internal set; }
        public int Completed { get; internal set; }
        public int Failed { get; internal set; }
        public float Percentage => Total == 0 ? 0 : 100f * Completed / Total;
        public string Detail { get; internal set; } = "No current-assets batch requested.";
        public string[] Results { get; internal set; } = Array.Empty<string>();
        internal AngelsAssetProgress Copy() => (AngelsAssetProgress)MemberwiseClone();
    }

    /// <summary>Explicit recursive first-party scans. Renaming preserves folders; reorganising preserves filenames.</summary>
    /// <remarks>Help: finish setup and review name/path lookups, save exclusions, then use the respective scan button.
    /// One asset completes at a time; progress counts outcomes, including visible failures. Cancel retains earlier changes.
    /// No scan starts on opening, enablement, reload or startup. Requests are not retried automatically.</remarks>
    public static class AngelsAssetBatch
    {
        private static readonly AngelsAssetProgress _rename = new AngelsAssetProgress(), _sort = new AngelsAssetProgress();
        private static CancellationTokenSource _cancel;
        private static Queue<string> _pending;
        private static AngelsAssetProgress _state;
        private static AngelsRenameRules _rules;
        private static string[] _ignores;
        private static string _guidance, _context;
        private static Task<AngelsCodexReply> _task;
        private static CancellationTokenSource _requestCancel;
        private static AngelsCodexInput _input;
        private static readonly List<string> _results = new List<string>();
        /// <summary>Whether either explicit batch owns the asset queue.</summary>
        public static bool Running => _state?.Running == true;
        /// <summary>Returns detached measured rename progress; never scans or sends requests.</summary>
        /// <returns>The AngelsAssetProgress result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static AngelsAssetProgress InspectRenaming() => !Running && AngelsAutoRename.Inspect().Enabled && AngelsAutoSort.ImportProgress.Pending > 0 ? AngelsAutoSort.ImportProgress : _rename.Copy();
        /// <summary>Returns detached measured reorganisation progress; never scans or sends requests.</summary>
        /// <returns>The AngelsAssetProgress result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static AngelsAssetProgress InspectReorganising() => !Running && AngelsAutoSort.Inspect().Settings.Enabled && AngelsAutoSort.ImportProgress.Pending > 0 ? AngelsAutoSort.ImportProgress : _sort.Copy();
        /// <summary>Notifies UI listeners when actual batch state changes.</summary>
        public static event Action Changed;
        /// <summary>Reviews and recursively scans current first-party project folders for Codex renaming in place.</summary>
        /// <param name="rules">Reviewed Codex connection and optional vocabulary.</param>
        /// <param name="referencesReviewed">Explicit name/string/path-reference acknowledgement.</param>
        /// <returns>True when the reviewed batch begins; false when cancelled.</returns>
        public static bool RenameCurrent(AngelsRenameRules rules, bool referencesReviewed) => Start(rules, referencesReviewed);
        /// <summary>Reviews and recursively scans current first-party folders for type-based placement, retaining names.</summary>
        /// <param name="referencesReviewed">Explicit string/path-reference acknowledgement.</param>
        /// <returns>True when the reviewed batch begins; false when cancelled.</returns>
        public static bool ReorganiseCurrent(bool referencesReviewed) => Start(null, referencesReviewed);
        /// <summary>Reads saved folder/asset exclusion identities without discovering or changing assets.</summary>
        /// <returns>A detached array of saved Unity GUIDs, including missing identities.</returns>
        public static string[] InspectIgnoredAssetGuids() => AngelsAutoSort.ReadIgnores().ToArray();
        /// <summary>Saves explicit project folders and individual asset exclusions for both operations; invalidates automatic consent.</summary>
        /// <param name="assets">Project asset objects and folders; scene objects and empty entries are rejected.</param>
        public static void SetIgnoredAssets(IEnumerable<UnityEngine.Object> assets)
        {
            if (assets == null) throw new ArgumentNullException(nameof(assets));
            var selected = assets.Take(4097).ToArray();
            if (selected.Any(asset => !asset || string.IsNullOrEmpty(AssetDatabase.GetAssetPath(asset)))) throw new ArgumentException("Choose project folders and asset files.");
            AngelsAutoSort.SaveIgnores(selected.Select(asset => AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(asset))).ToArray());
        }
        private static bool Start(AngelsRenameRules rules, bool reviewed)
        {
            AngelsOperations.RequireAvailable();
            if (Running) throw new InvalidOperationException("Finish or cancel the current asset batch first.");
            if (!reviewed) throw new InvalidOperationException("Review string/name/path lookups before scanning current assets.");
            if (!AssetDatabase.IsValidFolder("Assets/_Project")) throw new InvalidOperationException("Create the primary first-party project folders first.");
            if (rules != null) { rules.Validate(); if (rules.Source != ANGELS_NAMING_SOURCE.CODEX) throw new ArgumentException("Current-assets renaming uses Codex."); AngelsAssetNames.RequireGuidance(true); }
            var ignores = AngelsAutoSort.ReadIgnores();
            string[] all = AssetDatabase.FindAssets("", new[] { "Assets/_Project" });
            if (all.Length > 16384) throw new InvalidOperationException("The first-party scan exceeds 16384 identities. Review a smaller project scope.");
            string[] guids = all.Where(guid => Eligible(AssetDatabase.GUIDToAssetPath(guid), ignores)).OrderBy(guid => AssetDatabase.GUIDToAssetPath(guid), StringComparer.Ordinal).ToArray();
            string guidance = AngelsAssetMoves.FingerprintWithNaming();
            string context = rules == null ? "" : AngelsCodexProjectContext.Capture().Identity;
            string detail = (rules == null ? "Reorganise " : "Rename ") + guids.Length + " eligible first-party files recursively within Assets/_Project.\nIgnored folders/assets, scripts, vendor files and fixed contracts are excluded.\n" +
                (rules == null ? "Filenames are retained; registered destination folders must exist." : "Folders are retained. Codex estimates Type, Category and Description for every eligible file, including images and audio. This sends bounded Commandments, primary GDD and file evidence through your signed-in account. Uncertain legacy replies receive a labelled file-based estimate. Accuracy is not guaranteed.") +
                (rules?.AnalyseAudio == true ? "\n" + AngelsAudioAnalysis.Sharing : "") +
                "\nAny enabled automatic import policy is paused and its active request cancelled. Review automatic enablement again afterwards.\nReview string/path/name references. GUIDs are retained. Earlier changes remain after cancellation/failure. No automatic retry. Ignore entries: " + ignores.Length;
            if (!AngelsConfirmation.Confirm(rules == null ? "Review current-assets reorganisation" : "Review current-assets renaming", detail)) return false;
            if (guidance != AngelsAssetMoves.FingerprintWithNaming() || context != (rules == null ? "" : AngelsCodexProjectContext.Capture().Identity) || !ignores.SequenceEqual(AngelsAutoSort.ReadIgnores())) throw new InvalidOperationException("Context or exclusions changed during review. Review again.");
            rules?.Validate();
            AngelsAutoSort.PauseForCurrentBatch();
            _state = rules == null ? _sort : _rename; _state.Total = guids.Length; _state.Completed = _state.Failed = 0; _state.Running = guids.Length > 0;
            _state.Detail = guids.Length == 0 ? "No eligible first-party assets found." : "Starting current-assets batch."; _state.Results = Array.Empty<string>(); _results.Clear();
            _rules = rules?.Copy(); _ignores = ignores; _guidance = guidance; _context = context; _pending = new Queue<string>(guids); _cancel = new CancellationTokenSource();
            if (!Running) { _cancel.Dispose(); _cancel = null; }
            if (Running) { EditorApplication.update -= Tick; EditorApplication.update += Tick; AssemblyReloadEvents.beforeAssemblyReload += Cancel; EditorApplication.quitting += Cancel; }
            Notify(); return true;
        }
        internal static bool Eligible(string path, string[] ignores)
        {
            if (string.IsNullOrEmpty(path) || !path.StartsWith("Assets/_Project/", StringComparison.Ordinal) || AssetDatabase.IsValidFolder(path) || AngelsAutoSort.Ignored(path, ignores) || AngelsAssetMoves.ProtectedLocation(path)) return false;
            if (path == BuildForgeSetup.BootScenePath || path == BuildForgeSetup.DevelopmentScenePath) return false;
            try { AngelsAssetClassification.Types(path); return true; } catch (InvalidOperationException) { return false; }
        }
        internal static string ReorganisationFolder(string path)
        {
            string filename = Path.GetFileNameWithoutExtension(path), prefix = filename.Split('_')[0];
            string purpose = AngelsAssetClassification.Types(path).Contains(prefix) ? AngelsAssetClassification.Folder(path, filename) : AngelsAssetMoves.SuggestedFolder(path);
            return AngelsAutoSort.Organized(path, purpose) ? Path.GetDirectoryName(path).Replace('\\', '/') : purpose;
        }
        private static void Consent()
        {
            _cancel.Token.ThrowIfCancellationRequested();
            if (AngelsAssetMoves.FingerprintWithNaming() != _guidance || !AngelsAutoSort.ReadIgnores().SequenceEqual(_ignores) || _rules != null && AngelsCodexProjectContext.Capture().Identity != _context)
                throw new InvalidOperationException("Guidance, game design or exclusions changed; request a new batch.");
        }
        internal static void Tick()
        {
            if (!Running || AngelsOperations.UnavailableReason != null) return;
            try
            {
                Consent();
                string guid = _pending.Peek(), path = AssetDatabase.GUIDToAssetPath(guid);
                if (!Eligible(path, _ignores)) { FinishAsset(path + ": excluded or changed since scan.", false); return; }
                if (_task != null && !_task.IsCompleted)
                { string stage = _input?.Stage; if (!string.IsNullOrEmpty(stage) && _state.Detail != stage) { _state.Detail = stage; Notify(); } return; }
                AngelsCodexName name = null;
                if (_rules != null)
                {
                    if (_task == null) { _input = AngelsCodexNaming.Prepare(path, _rules); _requestCancel = CancellationTokenSource.CreateLinkedTokenSource(_cancel.Token); _task = AngelsCodexNaming.RequestAsync(_input, _requestCancel.Token); _state.Detail = "Estimating " + Path.GetFileName(path); Notify(); return; }
                    if (!_task.IsCompleted) return;
                    name = AngelsCodexNaming.Complete(_input, _task.GetAwaiter().GetResult(), _rules); RetireRequest();
                }
                string folder = _rules == null ? ReorganisationFolder(path) : Path.GetDirectoryName(path).Replace('\\', '/');
                string target = folder + "/" + (name == null ? Path.GetFileName(path) : name.Name + Path.GetExtension(path));
                if (name != null) target = AngelsNamingDestination.Allocate(path, folder, name);
                if (path == target) { if (name != null) AngelsOperations.Run(() => { Consent(); name.RequireCurrent(_rules); AngelsAssetClassification.MatchPrefabRoot(path, name.Name); return "Verified existing name and prefab root."; }); FinishAsset(path + ": " + (_rules == null ? "already organised." : "name estimated and verified; already matches."), false); return; }
                var destinations = new Dictionary<string, string> { [path] = target };
                var proof = name == null ? null : new Dictionary<string, AngelsCodexName> { [path] = name };
                var rows = AngelsAssetMoves.PreviewImported(destinations, _rules, proof); var row = rows[0];
                if (string.IsNullOrEmpty(row.Destination)) throw new InvalidOperationException(row.Outcome);
                row.PathReferencesReviewed = true; AngelsAssetMoves.ApplyImported(rows, Consent);
                FinishAsset(row.Outcome + (name == null ? "" : " — " + name.DisplayReason), false);
            }
            catch (Exception error) { _state.Detail = "Stopped: " + error.Message; if (_pending?.Count > 0) { _state.Failed++; _results.Add(AssetDatabase.GUIDToAssetPath(_pending.Peek()) + ": Failed — " + error.Message); } Stop(); }
        }
        private static void FinishAsset(string detail, bool failed)
        {
            RetireRequest();
            _pending.Dequeue(); _state.Completed++; if (failed) _state.Failed++; _results.Add(detail); if (_results.Count > 64) _results.RemoveAt(0);
            _state.Detail = _state.Completed + " / " + _state.Total + " assets processed. " + detail;
            if (_pending.Count == 0) { _state.Detail = "Completed " + _state.Completed + " assets; " + _state.Failed + " failures."; Stop(); } else Notify();
        }
        /// <summary>Cancels the owned request and remaining current-assets queue; earlier changes remain.</summary>
        public static void Cancel() { if (!Running) return; _state.Detail = "Cancelled after " + _state.Completed + " / " + _state.Total + " assets. Earlier changes remain."; Stop(); }
        private static void Stop()
        {
            RetireRequest(); _cancel?.Cancel(); _cancel?.Dispose(); _cancel = null; _pending?.Clear(); _state.Running = false;
            EditorApplication.update -= Tick; AssemblyReloadEvents.beforeAssemblyReload -= Cancel; EditorApplication.quitting -= Cancel; Notify();
        }
        private static void RetireRequest()
        {
            var task = _task; _task = null; _input = null;
            _requestCancel?.Cancel(); _requestCancel?.Dispose(); _requestCancel = null;
            if (task != null) task.ContinueWith(completed => { if (completed.IsFaulted) { var observed = completed.Exception; } }, TaskScheduler.Default);
        }
        private static void Notify() { if (_state != null) _state.Results = _results.ToArray(); foreach (Action listener in Changed?.GetInvocationList() ?? Array.Empty<Delegate>()) try { listener(); } catch (Exception error) { if (ForgeLog.CaptureAvailable) ForgeLog.Error("Asset progress listener failed: " + error.Message, FORGE_AUDIENCE.DEVELOPER, null, "Angels"); } }
    }
}

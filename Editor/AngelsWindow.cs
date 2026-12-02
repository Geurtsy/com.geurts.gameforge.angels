// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Geurts.GameForge.God.Editor;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Geurts.GameForge.Angels.Editor
{
    /// <summary>Seven project workflows with deliberate actions and an explicitly enabled, saved new-import policy. Opening/selection inspect only.</summary>
    public sealed partial class AngelsWindow : EditorWindow
    {
        private static readonly string[] _tools = { "Project folders", "Asset organization", "Project Git", "Unity ignore rules", "Codex guide", "Game design context", "FMOD Git attributes" };
        [SerializeField, Tooltip("The selected Angels workflow; opening a workflow does not apply it.")] private int _tool;
        private CommandmentsReadiness _foundation;
        private VisualElement _content;
        private HelpBox _status, _result;
        private CancellationTokenSource _lifetime;
        private Geurts.GameForge.God.BrickRegistry _registry;
        private ForgeEditorTheme _theme;
        private PropertyTree _moveTree;
        private AngelsAssetIgnores _ignoreDraft;
        private PropertyTree _ignoreTree;
        private AssetReview _review;
        private readonly AngelsSetupProvider _provider = new AngelsSetupProvider();
        private string _gitDetail = "Inspect Git to determine executable and repository state.";
        private string _branch = "main";
        private bool _gitInspecting;
        private Func<string> _pendingAction;
        private static string ProjectRoot => AngelsOperations.ProjectRoot;
        private bool Busy => AngelsOperations.UnavailableReason != null || _gitInspecting || _pendingAction != null;
        private string GuideKey => "GeurtsGameForge.Angels.GuideTarget." + Hash128.Compute(ProjectRoot);
        private string GuideTarget => EditorPrefs.GetString(GuideKey, "");
        internal static bool FmodSelected => EditorPrefs.GetBool("GeurtsGameForge.Angels.FmodSelected." + Hash128.Compute(ProjectRoot), false);
        /// <summary>Owns the temporary typed rows shown in the explicit selected-asset move review.</summary>
        private sealed class AssetReview : ScriptableObject
        {
            [FoldoutGroup("Selected assets", Expanded = true), BoxGroup("Selected assets/Moves", ShowLabel = false), TableList(AlwaysExpanded = true)] public List<AngelsAssetMove> Moves = new List<AngelsAssetMove>();
        }
        /// <summary>Opens the existing owner Editor tool with its supported initial section.</summary>
        [MenuItem("Tools/Geurts Game Forge/Angels", priority = 22), BrickEditorMenu(AngelsOperations.PackageId)]
        public static void Open() => OpenTool(0);
        /// <summary>Opens a selected owning tool without applying it.</summary>
        /// <param name="tool">The zero-based workflow index: folders, assets, Git, ignore, guide, design or FMOD attributes.</param>
        public static void OpenTool(int tool)
        {
            if (tool < 0 || tool >= _tools.Length) throw new ArgumentOutOfRangeException(nameof(tool));
            var window = ForgeEditorTheme.OpenWindow<AngelsWindow>(new Vector2(540, 440)); window.titleContent = new GUIContent("Forge Angels"); window._tool = tool;
            window.Refresh();
        }
        /// <summary>Attaches window-lifetime callbacks for local owner, package and project state changes.</summary>
        private void OnEnable()
        {
            _lifetime = new CancellationTokenSource();
            BindRegistry();
            AngelsOperations.Changed += ScheduleRefresh; CommandmentsIntegration.Changed += ScheduleRefresh; AngelsAutoSort.Changed += ScheduleRefresh; AngelsAssetBatch.Changed += ScheduleRefresh;
            EditorApplication.projectChanged += ScheduleRefresh;
        }
        /// <summary>Releases this view's subscriptions, queued actions and temporary authoring resources.</summary>
        private void OnDisable()
        {
            EditorApplication.delayCall -= ExecutePendingAction;
            _pendingAction = null;
            AngelsOperations.Changed -= ScheduleRefresh; CommandmentsIntegration.Changed -= ScheduleRefresh; AngelsAutoSort.Changed -= ScheduleRefresh; AngelsAssetBatch.Changed -= ScheduleRefresh;
            EditorApplication.projectChanged -= ScheduleRefresh; EditorApplication.delayCall -= Refresh;
            if (_registry != null) _registry.Changed -= ScheduleRefresh; _registry = null;
            _lifetime?.Cancel(); _lifetime?.Dispose(); _lifetime = null;
            _ignoreTree?.Dispose(); _ignoreTree = null; _moveTree?.Dispose(); _moveTree = null; _codexTree?.Dispose(); _codexTree = null;
            _audioTree?.Dispose(); _audioTree = null; _audioKeyDraft = "";
            if (_review) DestroyImmediate(_review); _review = null;
            _theme?.Dispose(); _theme = null;
        }
        /// <summary>Rebinds readiness callbacks if God replaces the active brick registry.</summary>
        private void OnInspectorUpdate() => BindRegistry();
        /// <summary>Moves the readiness subscription to the currently active God registry and schedules a refresh.</summary>
        private void BindRegistry()
        {
            if (_registry == Geurts.GameForge.God.BrickHost.Current) return;
            if (_registry != null) _registry.Changed -= ScheduleRefresh;
            _registry = Geurts.GameForge.God.BrickHost.Current;
            if (_registry != null) _registry.Changed += ScheduleRefresh;
            ScheduleRefresh();
        }
        /// <summary>Coalesces callbacks into one deferred owner-view refresh.</summary>
        private void ScheduleRefresh() { EditorApplication.delayCall -= Refresh; EditorApplication.delayCall += Refresh; }
        /// <summary>Builds the owner Editor controls while retaining drafts and leaving project changes explicit.</summary>
        public void CreateGUI()
        {
            rootVisualElement.Clear(); ForgeEditorTheme.ApplyToolkit(rootVisualElement);
            var scroll = new ScrollView(); rootVisualElement.Add(scroll);
            var page = new VisualElement(); page.AddToClassList("forge-page"); scroll.Add(page);
            page.Add(Wrapped("GEURTS  /  GAME FORGE", "forge-eyebrow")); page.Add(Wrapped("Angels project tools", "forge-title"));
            page.Add(Wrapped("Choose an independent workflow. Project artifacts remain yours when Angels is disabled or removed."));
            var choice = new DropdownField("Tool", _tools.ToList(), Math.Max(0, Math.Min(_tool, _tools.Length - 1))) { name = "angels-tool" };
            choice.RegisterValueChangedCallback(evt => { _tool = _tools.ToList().IndexOf(evt.newValue); Refresh(); }); page.Add(choice);
            _status = new HelpBox("Local guidance not checked.", HelpBoxMessageType.Info) { name = "angels-foundation" }; page.Add(_status);
            page.Add(new Button(CommandmentsIntegration.OpenWindow) { text = "Open Commandments in God" });
            page.Add(new Button(Refresh) { text = "Recheck selected tool", name = "angels-recheck" });
            _content = new VisualElement(); page.Add(_content);
            _result = new HelpBox("", HelpBoxMessageType.Info) { name = "angels-result" }; _result.style.display = DisplayStyle.None; page.Add(_result);
            Refresh();
        }
        /// <summary>Creates wrapped text for the owner tool layout.</summary>
        /// <param name="text">The displayed message.</param>
        /// <param name="className">Optional shared styling class.</param>
        /// <returns>The configured label.</returns>
        private static Label Wrapped(string text, string className = null)
        { var label = new Label(text); label.style.whiteSpace = WhiteSpace.Normal; if (className != null) label.AddToClassList(className); return label; }
        /// <summary>Rebuilds the selected tool from local readiness when operation guards permit.</summary>
        private void Refresh()
        {
            if (this == null || _content == null) return;
            if (AngelsOperations.Busy || EditorApplication.isCompiling || EditorApplication.isUpdating) { UpdateControls(); return; }
            _foundation = CommandmentsIntegration.InspectLocalFoundation();
            _status.text = _foundation.Reason + (AngelsOperations.UnavailableReason == null ? "" : "\n" + AngelsOperations.UnavailableReason);
            _status.messageType = _foundation.Ready ? HelpBoxMessageType.Info : HelpBoxMessageType.Warning;
            _content.Clear();
            _content.Add(Wrapped(_tools[_tool], "forge-card-title"));
            var help = new Foldout { text = "Help", value = false, name = "angels-tool-help" };
            help.Add(Wrapped(HelpForTool(_tool))); _content.Add(help);
            try
            {
                switch (_tool)
                {
                    case 0: DrawFolders(); break;
                    case 1: DrawAssetReview(); break;
                    case 2: DrawGit(); break;
                    case 3: DrawIgnore(); break;
                    case 4: DrawGuide(); break;
                    case 5: DrawGameDesign(); break;
                    case 6: DrawAttributes(); break;
                }
            }
            catch (Exception error) { _content.Add(new HelpBox(error.Message, HelpBoxMessageType.Warning)); }
            UpdateControls();
        }
        /// <summary>Returns local instructions and prerequisites for the selected owner workflow.</summary>
        /// <param name="tool">The selected tool index.</param>
        /// <returns>The corresponding Help content.</returns>
        private static string HelpForTool(int tool)
        {
            const string prerequisite = "Enable Angels in God and acquire compatible local Commandments first. ";
            string[] usage = {
                "Before every folder setup run, including reruns, open Commandments in God and choose Update Geurts Game Forge Commandments. Accept its fresh cancel-default confirmation and wait for verified success for the managed documentation, three Copilot files and portable root route. A metadata check, package update or saved automatic consent is insufficient. If Update is cancelled, fails or is unavailable offline, defer folder setup. Then return here and create only the approved missing full-project folders from that complete snapshot. Example: create the structure before reviewing material destinations. Existing contents remain intact. Resolve occupied files or linked/case-colliding paths before retrying. Bootstrap remains a separate God action.",
                "Organization is off by default. Set up Codex and primary game context, create destination folders, then choose an existing first-party source folder and review name/path contracts. Green means Complete; red means Incomplete. Renaming and Reorganising have separate buttons, current-assets scans, cancellation and large measured percentage bars. Save folder/asset exclusions in the Odin ignore list before review. Codex reads the local Commandments and registered primary Game Design Document, then chooses Type, Category and Description for all eligible non-code assets, including images and audio. Incoming moves and moved-folder descendants are included; assets present when enabled and reimports stay in place. Scripts, vendors and fixed Bootstrap identities are preserved. Prefab roots follow the final filename through Unity. Every eligible file receives a best estimate; uncertainty is labelled and occupied rename destinations use optional numeric version suffixes (_0, _1, _2 and onward) without overwriting. Optional Audio analysis uses actual recording excerpts through the separately billed OpenAI API before Codex matches the primary GDD; otherwise audio uses metadata. Save an API key securely and test the connection in the actual Odin audio setup box. No speakers or importer changes. Long clips use labelled start/middle/end excerpts; missing/invalid audio stops visibly. Account usage and exact shared documents are reviewed before enablement. One asset runs at a time, with a 30-second local decode limit, separate two-minute audio API and Codex timeouts and 128 pending assets maximum. Changed context, unsafe state or failures pause for fresh review without paid retries. Disable cancels queued work; earlier moves remain. Filename mode supplies the narrower legacy formatter with explicit category/image/audio choices. Explicit current-assets scans search Assets/_Project recursively; renaming retains folders and reorganising retains names. No scan starts on opening or enabling. Public APIs include AngelsAssetBatch.RenameCurrent, ReorganiseCurrent, InspectRenaming, InspectReorganising and Cancel; AngelsAutoSort.EnableOrganization, Inspect, Enable and Disable; AngelsAutoRename.Inspect, PreviewName, Enable and Disable; AngelsCodexNaming.InspectProjectContext and CheckConnectionAsync; AngelsAudioAnalysis.Inspect, SaveApiKey, ForgetApiKey and CheckConnectionAsync; AngelsAssetMoves.Preview and Apply.",
                "Inspect Git availability and repository ownership. If the active Unity project has no current or enclosing repository, review local initialization with main as its default branch. Example: create metadata for a new project. This does not stage files, commit or create a remote. Existing repositories receive inspection only. Public extension: AngelsGit.",
                "Install the approved Unity ignore payload only when the project-root file is absent. Example: protect generated Unity files before your own first commit. Existing differing rules are preserved and require manual review; an equivalent file needs no write.",
                "Choose an existing folder explicitly, including an outside-project folder if intended, then review its exact AGENTS.md target and overwrite. Example: install the guide beside your Unity project. Its absolute Commandments entry path must be reinstalled if the project moves. Enter, Escape and closing decline. Codex global settings are unchanged.",
                "Queue one to 32 explicit Markdown files and select a primary if wanted. Review every overwrite before importing. Example: import two design files while making the selected overview primary. Exact document bytes and unrelated manifest sections are preserved. No game-design context is required for bootstrap and no unrelated design files are discovered.",
                "Select an applicable FMOD workflow or install its integration, then review the approved attribute pair. Example: append LF rules after existing attributes while preserving their exact bytes. Existing conflicting or unsupported encodings require manual review; no Git-index or vendor asset changes occur."
            };
            return prerequisite + usage[tool] + " All supported task APIs are documented in AngelsProjectTools; actions recheck guidance and target drift.";
        }
        /// <summary>Applies current availability to the actions offered by the selected workflow.</summary>
        private void UpdateControls()
        {
            if (_content == null) return;
            bool allowed = !Busy && !AngelsAssetBatch.Running && _foundation?.Ready == true;
            foreach (var button in _content.Query<Button>(className: "angels-mutation").ToList()) button.SetEnabled(allowed);
            var naming = _content.Q<Button>("angels_auto_rename_enable");
            if (naming != null)
            {
                try { DraftRenameRules().Validate(); }
                catch (InvalidOperationException) { naming.SetEnabled(false); }
            }
            var scanRename = _content.Q<Button>("angels_rename_current"); if (scanRename != null) scanRename.SetEnabled(allowed && _renameSource == ANGELS_NAMING_SOURCE.CODEX);
            var audioCheck = _content.Q<Button>("angels_audio_check"); if (audioCheck != null) audioCheck.SetEnabled(allowed && _audioStatus?.Configured == true);
            _designControls?.SetEnabled(allowed);
        }
        /// <summary>Adds an owner action button to the current tool panel and tracks it for availability updates.</summary>
        /// <param name="text">The visible button label.</param>
        /// <param name="name">The stable element name used by the workflow.</param>
        /// <param name="action">The callback to invoke when enabled.</param>
        /// <returns>The created control.</returns>
        private Button ActionButton(string text, string name, Action action)
        { var button = new Button(action) { text = text, name = name }; button.AddToClassList("angels-mutation"); _content.Add(button); return button; }
        /// <summary>Queues one explicit action after UI Toolkit has finished dispatching the current click.</summary>
        /// <param name="action">The reviewed workflow to invoke once, if the view remains available.</param>
        private void Action(Func<string> action)
        {
            if (Busy) return;
            _pendingAction = action;
            EditorApplication.delayCall += ExecutePendingAction;
            UpdateControls();
        }
        /// <summary>Runs a queued workflow outside event dispatch, preserving confirmation and availability guards.</summary>
        private void ExecutePendingAction()
        {
            var action = _pendingAction;
            _pendingAction = null;
            if (action == null || this == null || _lifetime == null || _lifetime.IsCancellationRequested) return;
            // A modal event loop must not start inside the pointer event that requested it.
            // Recheck availability after deferral; a closed or disabled view never runs queued work.
            if (Busy) { Refresh(); return; }
            try { ShowResult(action(), false); }
            catch (Exception error) { ShowResult(error.Message, true); }
            finally { Refresh(); }
        }
        /// <summary>Displays the operation's actual result and error severity in the owning window.</summary>
        /// <param name="message">The visible result detail.</param>
        /// <param name="failed">Whether the operation failed.</param>
        private void ShowResult(string message, bool failed)
        { if (this == null || _result == null) return; _result.text = message; _result.messageType = failed ? HelpBoxMessageType.Error : HelpBoxMessageType.Info; _result.style.display = DisplayStyle.Flex; }
        /// <summary>Previews the authorized full-profile folder paths and offers separate create-only setup.</summary>
        private void DrawFolders()
        {
            _content.Add(new HelpBox("Information: Before every run, including reruns: open Commandments in God, choose Update Geurts Game Forge Commandments, accept its fresh confirmation and wait for verified success for the managed documentation, three Copilot files and portable root route. Then return and create folders from that complete snapshot. A check, package update or saved automatic consent is insufficient. Cancelled, failed or offline Update means defer folder setup.", HelpBoxMessageType.Info) { name = "angels_folder_update_guidance" });
            _content.Add(new Button(CommandmentsIntegration.OpenWindow) { text = "Open Commandments in God", name = "angels_open_commandments" });
            string[] paths = ForgeProjectLayout.Read(ProjectRoot);
            foreach (string path in paths) _content.Add(Wrapped((Directory.Exists(ForgeProjectPaths.SafePath(ProjectRoot, path)) ? "Exists Â· " : "Create Â· ") + path));
            _content.Add(Wrapped("Create only the approved missing folders. Existing files, folders, timestamps and obsolete roots are preserved."));
            ActionButton("Create missing project folders", "angels-create-folders", () => Action(_provider.CreateFolders));
        }
        /// <summary>Shows automatic setup and the explicitly selected asset preview and apply workflow.</summary>
        private void DrawAssetReview()
        {
            DrawAutoSort();
            var manual = new Foldout { text = "Review existing selected assets", value = false, viewDataKey = "angels_manual_assets" };
            _content.Add(manual);
            var originalContent = _content; _content = manual;
            try
            {
            _content.Add(Wrapped("Select individual first-party asset files in the Project window, then generate a preview. Review destinations and configured path references for each row. Resources, StreamingAssets, Addressables, scripts, fixed Bootstrap identities and vendor/generated assets are excluded."));
            _content.Add(new Button(() =>
            {
                try
                {
                    AngelsOperations.RequireAvailable();
                    _moveTree?.Dispose(); if (_review) DestroyImmediate(_review);
                    _review = CreateInstance<AssetReview>(); _review.hideFlags = HideFlags.HideAndDontSave;
                    _review.Moves = AngelsAssetMoves.Preview(Selection.objects.Select(AssetDatabase.GetAssetPath).Where(path => !string.IsNullOrEmpty(path)));
                    _moveTree = PropertyTree.Create(_review); Refresh();
                }
                catch (Exception error) { ShowResult(error.Message, true); }
            }) { text = "Preview selected assets", name = "angels-preview-assets" });
            var table = new IMGUIContainer(() => { _theme = _theme ?? new ForgeEditorTheme(); using (_theme.Scope()) _moveTree?.Draw(false); }); _content.Add(table);
            ActionButton("Review and apply selected moves", "angels-apply-assets", () => Action(() => AngelsAssetMoves.Apply(_review ? _review.Moves : Array.Empty<AngelsAssetMove>())));
            }
            finally { _content = originalContent; }
        }
        /// <summary>Shows local repository inspection and the separately reviewed initialization controls.</summary>
        private void DrawGit()
        {
            _content.Add(Wrapped("Project root: " + ProjectRoot + "\n" + _gitDetail));
            _content.Add(new Button(InspectGit) { text = "Inspect executable and repository", name = "angels-inspect-git" });
            var branch = new TextField("Initial branch") { value = _branch }; branch.RegisterValueChangedCallback(evt => _branch = evt.newValue); _content.Add(branch);
            ActionButton("Review local Git initialization", "angels-init-git", InitializeGit);
            _content.Add(Wrapped("Existing repositories and parent repositories are preserved. This tool creates local metadata only."));
        }
        /// <summary>Reads the active project's local Git classification and updates the owning view.</summary>
        private async void InspectGit()
        {
            if (_gitInspecting) return;
            _gitInspecting = true; UpdateControls();
            try { var result = await AngelsGit.InspectAsync(ProjectRoot, _lifetime.Token); _gitDetail = result.Detail; }
            catch (Exception error) { _gitDetail = error.Message; }
            finally { _gitInspecting = false; if (this != null) Refresh(); }
        }
        /// <summary>Starts the reviewed local Git workflow only when current owner guards permit.</summary>
        private async void InitializeGit()
        {
            if (Busy) return;
            try { ShowResult(await AngelsGit.InitializeAsync(ProjectRoot, _branch, _lifetime.Token), false); }
            catch (Exception error) { ShowResult(error.Message, true); }
            finally { if (this != null) Refresh(); }
        }
        /// <summary>Shows the approved ignore payload status and the separately reviewed create-only action.</summary>
        private void DrawIgnore()
        {
            bool complete = _provider.IsGitIgnoreInstalled(ProjectRoot);
            _content.Add(Wrapped(complete ? "Approved ignore rules verified. An identical/equivalent file remains unchanged." : "Install a missing approved .gitignore. Existing differing content is preserved exactly and requires manual review."));
            ActionButton("Install approved .gitignore", "angels-install-ignore", () => Action(() => _provider.InstallGitIgnore(ProjectRoot) ? "Approved .gitignore verified." : "Cancelled or existing differing .gitignore preserved. Review the file manually."));
        }
        /// <summary>Shows portable and selected-folder guides with separate exact-target actions.</summary>
        private void DrawGuide()
        {
            var rootGuide = AngelsProjectTools.InspectCodexRootGuide(ProjectRoot);
            _content.Add(Wrapped("Portable root guide: " + rootGuide.RoutingState + "\n" + rootGuide.Detail));
            ActionButton("Install portable project-root AGENTS.md", "angels-install-root-guide", () => Action(() => AngelsProjectTools.InstallCodexRootGuide(ProjectRoot) ? "Portable root guide verified; user instructions preserved." : "Guide installation cancelled; no changes made."));
            _content.Add(Wrapped("Selected target: " + (string.IsNullOrEmpty(GuideTarget) ? "None" : GuideTarget) + "\nEntry: " + CommandmentsIntegration.LocalEntryPath + "\nThe guide applies to its selected folder and descendants. Moving the project requires reinstalling its absolute entry path."));
            if (!string.IsNullOrEmpty(GuideTarget)) _content.Add(Wrapped(_provider.IsCodexGuideInstalled(ProjectRoot, GuideTarget) ? "Selected guide verified." : "Selected guide differs or is missing."));
            ActionButton("Choose existing folder and install AGENTS.md", "angels-install-guide", () => Action(() =>
            {
                string folder = EditorUtility.OpenFolderPanel("Choose existing AGENTS.md destination", ProjectRoot, "");
                if (string.IsNullOrEmpty(folder)) return "Guide selection cancelled; no changes made.";
                string target = Path.Combine(folder, "AGENTS.md");
                bool installed = _provider.InstallCodexGuide(ProjectRoot, target);
                if (installed) EditorPrefs.SetString(GuideKey, target);
                return installed ? "Guide verified at " + target : "Guide installation cancelled; no changes made.";
            }));
        }
        /// <summary>Offers explicit multi-file selection and the existing reviewed design import queue.</summary>
        private void DrawGameDesign()
        {
            _content.Add(Wrapped("Game design context is optional for foundation readiness. Only selected Markdown documents and the supported primary/import sections are changed."));
            ActionButton("Add Markdown files to queue", "import-game-design", () => Action(() =>
            {
                string[] sources = GameDesignFilePicker.Open(ProjectRoot);
                if (sources.Length == 0) return "File selection cancelled. The queue is unchanged.";
                if (!QueueGameDesignFiles(sources)) throw new InvalidOperationException("Choose existing Markdown (.md) files. The queue is unchanged.");
                return "Selected for import: " + _pendingDesignFiles.Count + ". Review the queue, then import selected documents.";
            }));
            CreateGameDesignControls(_content);
        }
        /// <summary>Shows optional FMOD applicability and the reviewed attributes action.</summary>
        private void DrawAttributes()
        {
            var selected = new Toggle("This project uses an FMOD workflow") { value = FmodSelected };
            selected.RegisterValueChangedCallback(evt => { EditorPrefs.SetBool("GeurtsGameForge.Angels.FmodSelected." + Hash128.Compute(ProjectRoot), evt.newValue); Refresh(); }); _content.Add(selected);
            bool applicable = AngelsSetupProvider.FmodApplicable();
            _content.Add(Wrapped(applicable ? "FMOD attributes are applicable. Existing bytes/BOM/rules remain unchanged; the approved pair is appended only when needed." : "Not applicable. Install or explicitly select an FMOD workflow before applying this tool."));
            if (applicable)
            {
                BuildForgeGitAttributes.Complete(ProjectRoot, out string detail); _content.Add(Wrapped(detail));
                ActionButton("Install FMOD LF attributes", "angels-install-attributes", () => Action(() => AngelsProjectTools.InstallFmodAttributes(ProjectRoot)));
            }
            _content.Add(Wrapped("Relocated FMOD folders, nested attributes and local Git overrides may change the effective result. No vendor files or tracking state are rewritten."));
        }
    }
}

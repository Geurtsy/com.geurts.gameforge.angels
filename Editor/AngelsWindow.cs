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
        private static readonly string[] Tools = { "Project folders", "Asset organization", "Project Git", "Unity ignore rules", "Codex guide", "Game design context", "FMOD Git attributes" };
        [SerializeField] private int _tool;
        private CommandmentsReadiness _foundation;
        private VisualElement _content;
        private HelpBox _status, _result;
        private CancellationTokenSource _lifetime;
        private Geurts.GameForge.God.BrickRegistry _registry;
        private ForgeEditorTheme _theme;
        private PropertyTree _moveTree;
        private AssetReview _review;
        private readonly AngelsSetupProvider _provider = new AngelsSetupProvider();
        private string _gitDetail = "Inspect Git to determine executable and repository state.";
        private string _branch = "main";
        private bool _gitInspecting;
        private static string ProjectRoot => AngelsOperations.ProjectRoot;
        private bool Busy => AngelsOperations.UnavailableReason != null || _gitInspecting;
        private string GuideKey => "GeurtsGameForge.Angels.GuideTarget." + Hash128.Compute(ProjectRoot);
        private string GuideTarget => EditorPrefs.GetString(GuideKey, "");
        internal static bool FmodSelected => EditorPrefs.GetBool("GeurtsGameForge.Angels.FmodSelected." + Hash128.Compute(ProjectRoot), false);
        private sealed class AssetReview : ScriptableObject
        {
            [FoldoutGroup("Selected assets", Expanded = true), BoxGroup("Selected assets/Moves", ShowLabel = false), TableList(AlwaysExpanded = true)] public List<AngelsAssetMove> Moves = new List<AngelsAssetMove>();
        }
        /// <summary>Opens the existing owner Editor tool with its supported initial section.</summary>
        [MenuItem("Tools/Geurts Game Forge/Angels", priority = 22), BrickEditorMenu(AngelsOperations.PackageId)]
        public static void Open() => OpenTool(0);
        /// <summary>Opens a selected owning tool without applying it.</summary>
        public static void OpenTool(int tool)
        {
            if (tool < 0 || tool >= Tools.Length) throw new ArgumentOutOfRangeException(nameof(tool));
            var window = ForgeEditorTheme.OpenWindow<AngelsWindow>(new Vector2(540, 440)); window.titleContent = new GUIContent("Forge Angels"); window._tool = tool;
            window.Refresh();
        }
        private void OnEnable()
        {
            _lifetime = new CancellationTokenSource();
            BindRegistry();
            AngelsOperations.Changed += ScheduleRefresh; CommandmentsIntegration.Changed += ScheduleRefresh; AngelsAutoSort.Changed += ScheduleRefresh;
            EditorApplication.projectChanged += ScheduleRefresh;
        }
        private void OnDisable()
        {
            AngelsOperations.Changed -= ScheduleRefresh; CommandmentsIntegration.Changed -= ScheduleRefresh; AngelsAutoSort.Changed -= ScheduleRefresh;
            EditorApplication.projectChanged -= ScheduleRefresh; EditorApplication.delayCall -= Refresh;
            if (_registry != null) _registry.Changed -= ScheduleRefresh; _registry = null;
            _lifetime?.Cancel(); _lifetime?.Dispose(); _lifetime = null;
            _moveTree?.Dispose(); _moveTree = null; _codexTree?.Dispose(); _codexTree = null;
            if (_review) DestroyImmediate(_review); _review = null;
            _theme?.Dispose(); _theme = null;
        }
        private void OnInspectorUpdate() => BindRegistry();
        private void BindRegistry()
        {
            if (_registry == Geurts.GameForge.God.BrickHost.Current) return;
            if (_registry != null) _registry.Changed -= ScheduleRefresh;
            _registry = Geurts.GameForge.God.BrickHost.Current;
            if (_registry != null) _registry.Changed += ScheduleRefresh;
            ScheduleRefresh();
        }
        private void ScheduleRefresh() { EditorApplication.delayCall -= Refresh; EditorApplication.delayCall += Refresh; }
        /// <summary>Builds the owner Editor controls while retaining drafts and leaving project changes explicit.</summary>
        public void CreateGUI()
        {
            rootVisualElement.Clear(); ForgeEditorTheme.ApplyToolkit(rootVisualElement);
            var scroll = new ScrollView(); rootVisualElement.Add(scroll);
            var page = new VisualElement(); page.AddToClassList("forge-page"); scroll.Add(page);
            page.Add(Wrapped("GEURTS  /  GAME FORGE", "forge-eyebrow")); page.Add(Wrapped("Angels project tools", "forge-title"));
            page.Add(Wrapped("Choose an independent workflow. Project artifacts remain yours when Angels is disabled or removed."));
            var choice = new DropdownField("Tool", Tools.ToList(), Math.Max(0, Math.Min(_tool, Tools.Length - 1))) { name = "angels-tool" };
            choice.RegisterValueChangedCallback(evt => { _tool = Tools.ToList().IndexOf(evt.newValue); Refresh(); }); page.Add(choice);
            _status = new HelpBox("Local guidance not checked.", HelpBoxMessageType.Info) { name = "angels-foundation" }; page.Add(_status);
            page.Add(new Button(CommandmentsIntegration.OpenWindow) { text = "Open Commandments in God" });
            page.Add(new Button(Refresh) { text = "Recheck selected tool", name = "angels-recheck" });
            _content = new VisualElement(); page.Add(_content);
            _result = new HelpBox("", HelpBoxMessageType.Info) { name = "angels-result" }; _result.style.display = DisplayStyle.None; page.Add(_result);
            Refresh();
        }
        private static Label Wrapped(string text, string className = null)
        { var label = new Label(text); label.style.whiteSpace = WhiteSpace.Normal; if (className != null) label.AddToClassList(className); return label; }
        private void Refresh()
        {
            if (this == null || _content == null) return;
            if (AngelsOperations.Busy || EditorApplication.isCompiling || EditorApplication.isUpdating) { UpdateControls(); return; }
            _foundation = CommandmentsIntegration.InspectLocalFoundation();
            _status.text = _foundation.Reason + (AngelsOperations.UnavailableReason == null ? "" : "\n" + AngelsOperations.UnavailableReason);
            _status.messageType = _foundation.Ready ? HelpBoxMessageType.Info : HelpBoxMessageType.Warning;
            _content.Clear();
            _content.Add(Wrapped(Tools[_tool], "forge-card-title"));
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
        private static string HelpForTool(int tool)
        {
            const string prerequisite = "Enable Angels in God and acquire compatible local Commandments first. ";
            string[] usage = {
                "Create only the approved missing full-project folders. Example: create the structure before reviewing material destinations. Existing contents remain intact. Resolve occupied files or linked/case-colliding paths before retrying. Bootstrap remains a separate God action.",
                "Automatic renaming is also off by default. Choose an established CapitalCamelCase category, image purpose and audio kind before its separate review. Example: brick wall.mat becomes MAT_Environment_BrickWall.mat. Description comes from the filename unless you select Codex visual naming. Codex chooses Type, Category and Description using a bounded image preview when available, original filename, asset metadata and your explicit naming context through the existing sign-in; account usage applies. Setup appears first: find or choose Codex, test the connection and primary GDD, create destination folders, choose the first-party source and review naming/path contracts. Green means Complete and red means Incomplete. Review and enable Codex organization enables both options together. Codex settings use real Odin boxes. Confident concrete suggestions apply automatically; uncertainty is skipped and suggestions can still be mistaken. The local Commandments and manifest-selected primary game-design document are shared with each preview. Review their exact paths and usage before enabling; changed or missing context pauses naming. No supporting GDD or whole-project scan occurs. Images and audio are always considered in Codex mode. Audio supplies filename and clip metadata; it is not listened to or transcribed. Animation is not played. One request at a time, two-minute timeout, 128 pending imports maximum; failures or interrupted requests pause without automatic retry. Public connection API: AngelsCodexNaming.CheckConnectionAsync. Codex chooses all three Type_Category_Description segments, including for already structured incoming names. Prefab root names are saved to match the new filename. Sorting and naming share one scope and history; each enablement reviews both saved options and records a new baseline, leaving pending imports unchanged. Review string/name/path lookups and external contracts. Public naming APIs: AngelsAutoRename.Inspect, PreviewName, Enable and Disable. Automatic sorting is off by default. Create the project folders, save/close dirty or untitled scenes, choose an existing first-party import folder, confirm ownership and review string/path loaders, then enable. Example: new materials imported into Assets/_Project are moved to Materials while retaining filenames and GUIDs. Assets already present when enabled and reimports stay in place. Incoming moves and moved-folder descendants enter the queue. Vendor/generated/special folders, scripts and fixed Bootstrap identities are excluded; Addressables blocks moves until supported. Missing history, changed guidance or unsafe state pauses automatic work; review and enable again. Disable drops queued work; earlier moves remain. Recent results explain skips and failures. Existing assets use the separate selected preview/apply workflow with per-row path review. Public APIs: AngelsAutoSort.Inspect, Enable, Disable; AngelsAssetMoves.Preview and Apply.",
                "Inspect Git availability and repository ownership. If the active Unity project has no current or enclosing repository, review local initialization with main as its default branch. Example: create metadata for a new project. This does not stage files, commit or create a remote. Existing repositories receive inspection only. Public extension: AngelsGit.",
                "Install the approved Unity ignore payload only when the project-root file is absent. Example: protect generated Unity files before your own first commit. Existing differing rules are preserved and require manual review; an equivalent file needs no write.",
                "Choose an existing folder explicitly, including an outside-project folder if intended, then review its exact AGENTS.md target and overwrite. Example: install the guide beside your Unity project. Its absolute Commandments entry path must be reinstalled if the project moves. Enter, Escape and closing decline. Codex global settings are unchanged.",
                "Queue one to 32 explicit Markdown files and select a primary if wanted. Review every overwrite before importing. Example: import two design files while making the selected overview primary. Exact document bytes and unrelated manifest sections are preserved. No game-design context is required for bootstrap and no unrelated design files are discovered.",
                "Select an applicable FMOD workflow or install its integration, then review the approved attribute pair. Example: append LF rules after existing attributes while preserving their exact bytes. Existing conflicting or unsupported encodings require manual review; no Git-index or vendor asset changes occur."
            };
            return prerequisite + usage[tool] + " All supported task APIs are documented in AngelsProjectTools; actions recheck guidance and target drift.";
        }
        private void UpdateControls()
        {
            if (_content == null) return;
            bool allowed = !Busy && _foundation?.Ready == true;
            foreach (var button in _content.Query<Button>(className: "angels-mutation").ToList()) button.SetEnabled(allowed);
            var naming = _content.Q<Button>("angels_auto_rename_enable");
            if (naming != null)
            {
                try { DraftRenameRules().Validate(); }
                catch (InvalidOperationException) { naming.SetEnabled(false); }
            }
            _designControls?.SetEnabled(allowed);
        }
        private Button ActionButton(string text, string name, Action action)
        { var button = new Button(action) { text = text, name = name }; button.AddToClassList("angels-mutation"); _content.Add(button); return button; }
        private void Action(Func<string> action)
        {
            if (Busy) return;
            try { ShowResult(action(), false); }
            catch (Exception error) { ShowResult(error.Message, true); }
            finally { Refresh(); }
        }
        private void ShowResult(string message, bool failed)
        { if (this == null || _result == null) return; _result.text = message; _result.messageType = failed ? HelpBoxMessageType.Error : HelpBoxMessageType.Info; _result.style.display = DisplayStyle.Flex; }
        private void DrawFolders()
        {
            string[] paths = ForgeProjectLayout.Read(ProjectRoot);
            foreach (string path in paths) _content.Add(Wrapped((Directory.Exists(ForgeProjectPaths.SafePath(ProjectRoot, path)) ? "Exists · " : "Create · ") + path));
            _content.Add(Wrapped("Create only the approved missing folders. Existing files, folders, timestamps and obsolete roots are preserved."));
            ActionButton("Create missing project folders", "angels-create-folders", () => Action(_provider.CreateFolders));
        }
        private void DrawAssetReview()
        {
            DrawAutoSort();
            var manual = new Foldout { text = "Review existing selected assets", value = false, viewDataKey = "angels_manual_assets" };
            _content.Add(manual);
            var originalContent = _content; _content = manual;
            try
            {
            _content.Add(Wrapped("Select individual first-party asset files in the Project window, then generate a preview. Review destinations and configured path references for each row. Resources, StreamingAssets, Addressables, scripts, scenes and vendor/generated assets are excluded."));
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
        private void DrawGit()
        {
            _content.Add(Wrapped("Project root: " + ProjectRoot + "\n" + _gitDetail));
            _content.Add(new Button(InspectGit) { text = "Inspect executable and repository", name = "angels-inspect-git" });
            var branch = new TextField("Initial branch") { value = _branch }; branch.RegisterValueChangedCallback(evt => _branch = evt.newValue); _content.Add(branch);
            ActionButton("Review local Git initialization", "angels-init-git", InitializeGit);
            _content.Add(Wrapped("Existing repositories and parent repositories are preserved. This tool creates local metadata only."));
        }
        private async void InspectGit()
        {
            if (_gitInspecting) return;
            _gitInspecting = true; UpdateControls();
            try { var result = await AngelsGit.InspectAsync(ProjectRoot, _lifetime.Token); _gitDetail = result.Detail; }
            catch (Exception error) { _gitDetail = error.Message; }
            finally { _gitInspecting = false; if (this != null) Refresh(); }
        }
        private async void InitializeGit()
        {
            if (Busy) return;
            try { ShowResult(await AngelsGit.InitializeAsync(ProjectRoot, _branch, _lifetime.Token), false); }
            catch (Exception error) { ShowResult(error.Message, true); }
            finally { if (this != null) Refresh(); }
        }
        private void DrawIgnore()
        {
            bool complete = _provider.IsGitIgnoreInstalled(ProjectRoot);
            _content.Add(Wrapped(complete ? "Approved ignore rules verified. An identical/equivalent file remains unchanged." : "Install a missing approved .gitignore. Existing differing content is preserved exactly and requires manual review."));
            ActionButton("Install approved .gitignore", "angels-install-ignore", () => Action(() => _provider.InstallGitIgnore(ProjectRoot) ? "Approved .gitignore verified." : "Cancelled or existing differing .gitignore preserved. Review the file manually."));
        }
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
        private void DrawGameDesign()
        {
            _content.Add(Wrapped("Game design context is optional for foundation readiness. Only selected Markdown documents and the supported primary/import sections are changed."));
            ActionButton("Add Markdown file to queue", "import-game-design", () =>
            {
                if (Busy) return;
                string source = EditorUtility.OpenFilePanel("Add Game Design Document (.md)", ProjectRoot, "md");
                if (!string.IsNullOrEmpty(source)) QueueGameDesignFiles(new[] { source });
            });
            CreateGameDesignControls(_content);
        }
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

// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Linq;
using System.IO;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using Geurts.GameForge.God.Editor;

namespace Geurts.GameForge.Angels.Editor
{
    public sealed partial class AngelsWindow
    {
        [SerializeField, Tooltip("Draft first-party folder to watch after explicit enablement.")] private string _sortFolder;
        [SerializeField, Tooltip("Include ordinary children of the watched source folder.")] private bool _sortRecursive = true;
        private bool _sortFirstParty, _sortPathsReviewed;
        [SerializeField, Tooltip("Reviewed CapitalCamelCase category for new imported asset names.")] private string _renameCategory = "";
        [SerializeField, Tooltip("Explicit semantic purpose of images in the shared import scope.")] private ANGELS_IMAGE_PURPOSE _renameImages;
        [SerializeField, Tooltip("Explicit semantic purpose of recordings in the shared import scope.")] private ANGELS_AUDIO_PURPOSE _renameAudio;
        [SerializeField, Tooltip("Local filename formatting or optional Codex visual naming.")] private ANGELS_NAMING_SOURCE _renameSource;
        [SerializeField, Tooltip("Explicit installed Codex executable used after review.")] private string _renameCodex = "";
        [SerializeField, Tooltip("Naming context sent with previews after explicit enablement.")] private string _renameContext = "";
        private bool _renameDraftLoaded;
        private string _codexConnection = "Codex connection not checked.";
        private AngelsCodexContextStatus _codexProjectContext;
        private AngelsCodexSetup _codexDraft;
        private PropertyTree _codexTree;
        private bool _codexConnected, _codexChecking;

        /// <summary>Builds the local import organization workflow with setup, scope, review and operation controls.</summary>
        private void DrawAutoSort()
        {
            var state = AngelsAutoSort.Inspect();
            var renameState = AngelsAutoRename.Inspect();
            if (!_renameDraftLoaded) { _renameCategory = renameState.Rules.Category; _renameImages = renameState.Rules.Images; _renameAudio = renameState.Rules.Audio;
                _renameSource = renameState.Enabled ? renameState.Rules.Source : ANGELS_NAMING_SOURCE.CODEX; _renameCodex = renameState.Rules.CodexExecutable; _renameContext = renameState.Rules.CodexContext;
                _analyseAudio = renameState.Rules.AnalyseAudio; _audioCredentialIdentity = renameState.Rules.AudioCredentialIdentity; _renameDraftLoaded = true; }
            if (string.IsNullOrEmpty(_sortFolder)) { _sortFolder = state.Settings.SourceFolder; _sortRecursive = state.Settings.IncludeSubfolders; }
            if (_renameSource == ANGELS_NAMING_SOURCE.CODEX) DrawCodexNaming(_content);
            DrawOrganizationDestination(_content);
            var section = new Foldout { text = "3. First-party folder setup" + (state.Paused || renameState.Paused ? " · ⚠ Warning: paused" : ""), value = true, viewDataKey = "angels_auto_sort" };
            section.AddToClassList("forge-card");
            bool scopeReady = false;
            try { AngelsAutoSort.ValidateScope(_sortFolder); scopeReady = _sortFirstParty && _sortPathsReviewed; } catch (Exception) { }
            SetupOutline(section, scopeReady); section.text += scopeReady ? " — Complete" : " — Incomplete"; _content.Add(section);
            var instructions = new HelpBox("Information: current-assets scans search all primary first-party folders under Assets/_Project. Choose the automatic import folder below. Use each operation’s own review button below. Each review records existing assets and drops pending work. New imports and assets moved into this approved folder are processed as soon as Unity and Codex finish their checks.", HelpBoxMessageType.Info);
            instructions.style.borderLeftColor = ForgeEditorTheme.Text; section.Add(instructions);
            string status = state.Settings.Enabled ? (state.Paused ? "Paused" : state.Active ? "Enabled" : "Waiting for Angels") : "Off";
            var statusBox = new HelpBox((state.Paused ? "Warning: " : "Information: ") + status + " — " + state.Detail +
                (state.Settings.Enabled ? "\nSaved source: " + state.Settings.SourceFolder + (state.Settings.IncludeSubfolders ? " (including subfolders)" : " (this folder only)") : ""), state.Paused ? HelpBoxMessageType.Warning : HelpBoxMessageType.Info) { name = "angels_auto_sort_status" };
            statusBox.style.borderLeftColor = state.Paused ? ForgeEditorTheme.Warning : ForgeEditorTheme.Border; section.Add(statusBox);
            var folder = new ObjectField("First-party source folder") { name = "angels_auto_sort_folder", objectType = typeof(DefaultAsset), allowSceneObjects = false, value = AssetDatabase.LoadAssetAtPath<DefaultAsset>(_sortFolder) };
            folder.RegisterValueChangedCallback(evt => { _sortFolder = evt.newValue ? AssetDatabase.GetAssetPath(evt.newValue) : ""; _sortFirstParty = false; _sortPathsReviewed = false; Refresh(); }); section.Add(folder);
            var children = new Toggle("Include subfolders") { value = _sortRecursive, name = "angels_auto_sort_recursive" };
            children.RegisterValueChangedCallback(evt => { _sortRecursive = evt.newValue; _sortFirstParty = false; _sortPathsReviewed = false; Refresh(); }); section.Add(children);
            var ownership = new Toggle("The automatic source and primary project folders contain first-party content") { value = _sortFirstParty, name = "angels_auto_sort_first_party" };
            ownership.RegisterValueChangedCallback(evt => { _sortFirstParty = evt.newValue; ScheduleRefresh(); }); section.Add(ownership);
            var paths = new Toggle("I reviewed string/name/path lookups and contracts") { value = _sortPathsReviewed, name = "angels_auto_sort_path_review" };
            paths.RegisterValueChangedCallback(evt => { _sortPathsReviewed = evt.newValue; ScheduleRefresh(); }); section.Add(paths);
            foreach (var control in new VisualElement[] { folder, children, ownership, paths }) control.style.marginBottom = 8;
            var warning = new HelpBox("Warning: save or close dirty/untitled scenes before imports are sorted. Vendor/generated/special folders and Addressables are excluded. Missing destinations stop the batch. Reorganisation reports collisions; naming uses optional numeric version suffixes (_0, _1, _2 and onward). A failed or paused batch needs a new explicit review; earlier moves remain.", HelpBoxMessageType.Warning);
            warning.style.borderLeftColor = ForgeEditorTheme.Warning; section.Add(warning);
            DrawIgnoreList(_content);
            DrawAutoRename(_content, renameState);
            section = new Foldout { text = "6. Reorganising", value = true, name = "angels_reorganising_section", viewDataKey = "angels_reorganising" };
            section.AddToClassList("forge-card"); _content.Add(section); section.Add(statusBox);
            section.Add(Wrapped("Move assets into their registered first-party folders while retaining filenames. Automatic sorting and the current-assets scan have separate actions."));
            DrawAssetProgress(section, false);
            var scanSort = new Button(() => Action(() => AngelsAssetBatch.ReorganiseCurrent(_sortFirstParty && _sortPathsReviewed) ? "Current first-party reorganisation requested." : "Review cancelled."))
                { text = "Search first-party folders and reorganise current assets", name = "angels_reorganise_current" };
            scanSort.AddToClassList("angels-mutation"); scanSort.SetEnabled(!AngelsAssetBatch.Running); section.Add(scanSort);
            var cancelSort = new Button(() => AngelsAssetBatch.Cancel()) { text = "Cancel reorganisation batch", name = "angels_reorganise_cancel" }; cancelSort.SetEnabled(AngelsAssetBatch.Running && AngelsAssetBatch.InspectReorganising().Running); section.Add(cancelSort);
            var enable = new Button(() => Action(() => AngelsAutoSort.Enable(_sortFolder, _sortRecursive, _sortFirstParty, _sortPathsReviewed) ? "Saved automatic import policy. Existing assets remain in place." : "Enablement cancelled; saved policy unchanged."))
                { text = state.Settings.Enabled ? "Review and enable with these settings" : "Review and enable automatic sorting", name = "angels_auto_sort_enable" };
            enable.AddToClassList("angels-mutation"); section.Add(enable);
            var disable = new Button(() =>
            {
                if (AngelsOperations.Busy) return;
                try { AngelsAutoSort.Disable(); ShowResult("Automatic sorting disabled. Queued work dropped; earlier moves remain.", false); }
                catch (Exception error) { ShowResult(error.Message, true); }
                finally { Refresh(); }
            }) { text = "Disable automatic sorting", name = "angels_auto_sort_disable" };
            disable.SetEnabled(state.Settings.Enabled); section.Add(disable);
            section.Add(new Button(() => { _tool = 0; Refresh(); }) { text = "Open project folder setup", name = "angels_auto_sort_folders" });

            var recent = new Foldout { text = "Recent automatic-import results (" + state.RecentResults.Length + ")", value = false, viewDataKey = "angels_auto_sort_results" };
            foreach (string result in state.RecentResults) recent.Add(Wrapped(result));
            if (state.RecentResults.Length == 0) recent.Add(Wrapped("No automatic import outcomes recorded. Enabling never moves existing assets."));
            section.Add(recent);
        }

        /// <summary>Displays independent naming options and actions using the current owner status.</summary>
        /// <param name="parent">The owning organization panel.</param>
        /// <param name="state">The current naming configuration and progress.</param>
        private void DrawAutoRename(VisualElement parent, AngelsAutoRenameStatus state)
        {
            var section = new Foldout { text = "5. Renaming" + (state.Paused ? " · ⚠ Warning: paused" : ""), name = "angels_renaming_section", value = true, viewDataKey = "angels_auto_rename" };
            section.AddToClassList("forge-card"); section.style.marginTop = 16;
            parent.Add(section);
            string status = state.Enabled ? state.Paused ? "Paused" : state.Active ? "Enabled" : "Waiting for Angels" : "Off";
            var statusBox = new HelpBox((state.Paused ? "Warning: " : "Information: ") + status + " — " + state.Detail +
                (state.Enabled ? "\nSaved source: " + state.SourceFolder + (state.IncludeSubfolders ? " (including subfolders)" : " (this folder only)") +
                (state.Rules.Source == ANGELS_NAMING_SOURCE.CODEX ? "\nSaved naming source: Codex — Type, Category and Description; images and audio included." :
                "\nSaved naming category: " + state.Rules.Category + "; images: " + state.Rules.Images + "; audio: " + state.Rules.Audio + "; naming source: " + state.Rules.Source) : ""),
                state.Paused ? HelpBoxMessageType.Warning : HelpBoxMessageType.Info) { name = "angels_auto_rename_status" };
            statusBox.style.borderLeftColor = state.Paused ? ForgeEditorTheme.Warning : ForgeEditorTheme.Border; section.Add(statusBox);
            var information = new HelpBox("Information: Codex chooses Type, Category and Description for every eligible first-party non-code asset, including images and audio. Existing structured names are reviewed too when assets enter the folder. Prefab filenames and roots match. Scripts, vendor content and fixed contracts are preserved. Every eligible file gets a best estimate. Uncertain estimates are labelled; occupied names receive the documented optional _VersionNumber (_0, _1, _2 and onward).", HelpBoxMessageType.Info);
            information.style.borderLeftColor = ForgeEditorTheme.Text; section.Add(information);
            var source = new EnumField("Choose asset names using", _renameSource) { name = "angels_rename_source" };
            source.RegisterValueChangedCallback(evt => { _renameSource = (ANGELS_NAMING_SOURCE)evt.newValue; _sortPathsReviewed = false; Refresh(); });
            source.style.marginBottom = 8; section.Add(source);
            if (_renameSource == ANGELS_NAMING_SOURCE.FILENAME)
            {
            var category = new TextField("Naming category") { value = _renameCategory, name = "angels_auto_rename_category", isDelayed = true };
            category.RegisterValueChangedCallback(evt => { _renameCategory = evt.newValue; _sortPathsReviewed = false; Refresh(); }); section.Add(category);
            var images = new EnumField("Images in this scope", _renameImages) { name = "angels_auto_rename_images" };
            images.RegisterValueChangedCallback(evt => { _renameImages = (ANGELS_IMAGE_PURPOSE)evt.newValue; _sortPathsReviewed = false; Refresh(); }); section.Add(images);
            var audio = new EnumField("Audio in this scope", _renameAudio) { name = "angels_auto_rename_audio" };
            audio.RegisterValueChangedCallback(evt => { _renameAudio = (ANGELS_AUDIO_PURPOSE)evt.newValue; _sortPathsReviewed = false; Refresh(); }); section.Add(audio);
            foreach (var control in new VisualElement[] { category, images, audio }) control.style.marginBottom = 8;
            }

            DrawAssetProgress(section, true);
            var scanRename = new Button(() => Action(() => AngelsAssetBatch.RenameCurrent(DraftRenameRules(), _sortFirstParty && _sortPathsReviewed) ? "Current first-party renaming requested." : "Review cancelled."))
                { text = "Search first-party folders and rename current assets", name = "angels_rename_current" };
            scanRename.AddToClassList("angels-mutation"); scanRename.SetEnabled(!AngelsAssetBatch.Running && _renameSource == ANGELS_NAMING_SOURCE.CODEX); section.Add(scanRename);
            var cancelRename = new Button(() => AngelsAssetBatch.Cancel()) { text = "Cancel renaming batch", name = "angels_rename_cancel" }; cancelRename.SetEnabled(AngelsAssetBatch.Running && AngelsAssetBatch.InspectRenaming().Running); section.Add(cancelRename);
            var rules = DraftRenameRules();
            try { rules.Validate(); }
            catch (Exception error)
            {
                bool warning = state.Enabled || !string.IsNullOrEmpty(_renameCategory);
                var finding = new HelpBox((warning ? "Warning: " : "Information: ") + error.Message, warning ? HelpBoxMessageType.Warning : HelpBoxMessageType.Info);
                finding.style.borderLeftColor = warning ? ForgeEditorTheme.Warning : ForgeEditorTheme.Text; section.Add(finding);
                if (warning) section.text += " · ⚠ Warning: check naming settings";
            }
            var enable = new Button(() => Action(() => AngelsAutoRename.Enable(_sortFolder, _sortRecursive, rules, _sortFirstParty, _sortPathsReviewed) ? "Saved automatic naming policy. Existing names remain unchanged." : "Naming review cancelled; saved policy unchanged."))
                { text = state.Enabled ? "Review and enable naming with these settings" : "Review and enable automatic renaming", name = "angels_auto_rename_enable" };
            enable.AddToClassList("angels-mutation"); section.Add(enable);
            var disable = new Button(() =>
            {
                if (AngelsOperations.Busy) return;
                try { AngelsAutoRename.Disable(); ShowResult("Automatic renaming disabled. Queued work dropped; earlier changes remain.", false); }
                catch (Exception error) { ShowResult(error.Message, true); }
                finally { Refresh(); }
            }) { text = "Disable automatic renaming", name = "angels_auto_rename_disable" };
            disable.SetEnabled(state.Enabled); section.Add(disable);
        }
        /// <summary>Shows the typed ignore-list editor and explicit save action shared by both organization workflows.</summary>
        /// <param name="parent">The owning organization panel.</param>
        private void DrawIgnoreList(VisualElement parent)
        {
            var section = new Foldout { text = "4. Ignore list", name = "angels_ignore_section", value = true, viewDataKey = "angels_asset_ignores" }; section.AddToClassList("forge-card"); parent.Add(section);
            section.Add(Wrapped("Ignored folders include all descendants. Individual assets and folders are excluded from both operations. Save changes before reviewing automatic enablement or starting a scan."));
            _ignoreDraft ??= AngelsAssetIgnores.Load(); _ignoreTree ??= PropertyTree.Create(_ignoreDraft);
            section.Add(new IMGUIContainer(() => { _theme ??= new ForgeEditorTheme(); using (_theme.Scope()) _ignoreTree?.Draw(false); }) { name = "angels_ignore_authoring" });
            var save = new Button(() => Action(() => { _ignoreDraft.Save(); return "Ignore list saved. Review automatic enablement again if enabled."; })) { text = "Save ignore list", name = "angels_ignore_save" }; save.AddToClassList("angels-mutation"); section.Add(save);
            if (_ignoreDraft.Missing.Length > 0) section.Add(Wrapped(_ignoreDraft.Missing.Length + " missing asset identities are retained in the saved exclusions."));
        }
        /// <summary>Shows measured progress and recent outcomes for one explicit operation.</summary>
        /// <param name="parent">The section receiving the progress controls.</param>
        /// <param name="renaming">Whether the section represents renaming instead of reorganising.</param>
        private void DrawAssetProgress(VisualElement parent, bool renaming)
        {
            var state = renaming ? AngelsAssetBatch.InspectRenaming() : AngelsAssetBatch.InspectReorganising();
            var progress = new ProgressBar { lowValue = 0, highValue = 100, value = state.Percentage, title = state.Percentage.ToString("0") + "% — " + state.Completed + " / " + state.Total + " assets", name = renaming ? "angels_rename_progress" : "angels_reorganise_progress" };
            foreach (string className in new[] { "unity-progress-bar__container", "unity-progress-bar__background", "unity-progress-bar__progress" })
            {
                var part = progress.Q(className: className); if (part != null) { part.style.height = 40; part.style.minHeight = 40; }
            }
            var fill = progress.Q(className: "unity-progress-bar__progress"); if (fill != null) fill.style.backgroundColor = state.Percentage >= 100 ? ForgeEditorTheme.Green : ForgeEditorTheme.Border;
            var title = progress.Q(className: "unity-progress-bar__title"); if (title != null) { title.style.height = 40; title.style.fontSize = 14; title.style.unityTextAlign = TextAnchor.MiddleCenter; title.style.color = state.Percentage >= 100 ? ForgeEditorTheme.Background : ForgeEditorTheme.Text; }
            progress.style.height = 40; progress.style.minHeight = 40; progress.style.marginTop = 12; progress.style.marginBottom = 12; parent.Add(progress);
            parent.Add(Wrapped(state.Detail));
            var results = new Foldout { text = "Current-assets results (" + state.Results.Length + ")", value = false }; foreach (string result in state.Results) results.Add(Wrapped(result)); parent.Add(results);
        }
        /// <summary>Captures the currently edited source, naming and optional audio settings for review.</summary>
        /// <returns>An unsaved draft whose effects still require owner approval.</returns>
        private AngelsRenameRules DraftRenameRules() => new AngelsRenameRules { Category = _renameCategory, Images = _renameImages, Audio = _renameAudio,
            Source = _renameSource, CodexExecutable = _renameCodex, CodexContext = _renameContext, AnalyseAudio = _analyseAudio, AudioCredentialIdentity = _audioCredentialIdentity };
        /// <summary>Displays local context and prerequisites before offering connection review.</summary>
        /// <param name="parent">The owning organization panel.</param>
        private void DrawCodexNaming(VisualElement parent)
        {
            var project = _codexProjectContext ??= AngelsCodexNaming.InspectProjectContext();
            var section = new Foldout { text = "1. Codex setup and game context", value = true, viewDataKey = "angels_codex_naming" };
            section.AddToClassList("forge-card");
            SetupOutline(section, _codexConnected && project.Ready, _codexChecking); parent.Add(section);
            var warning = new HelpBox("Warning: Codex receives bounded asset evidence, images when available, Commandments and the primary game document through your existing sign-in. This uses account usage. Optional audio analysis sends actual recording excerpts through the separately billed OpenAI API below; otherwise audio uses metadata. Animation is not played. Best estimates apply automatically after review; uncertain identities are labelled in Recent results.", HelpBoxMessageType.Warning);
            warning.style.borderLeftColor = ForgeEditorTheme.Warning; section.Add(warning);
            // Retain the same target/tree across status refreshes so Odin group contexts and authored drafts survive.
            _codexDraft ??= new AngelsCodexSetup();
            _codexDraft.Executable = _renameCodex; _codexDraft.Notes = _renameContext;
            _codexDraft.Changed = () =>
            {
                bool connectionChanged = _renameCodex != _codexDraft.Executable;
                _renameCodex = _codexDraft.Executable; _renameContext = _codexDraft.Notes; _sortPathsReviewed = false;
                if (connectionChanged) { _codexConnected = false; _codexConnection = "Codex connection not checked."; }
                ScheduleRefresh();
            };
            _codexTree ??= PropertyTree.Create(_codexDraft);
            var authoring = new IMGUIContainer(() =>
            {
                _theme ??= new ForgeEditorTheme();
                using (_theme.Scope()) _codexTree?.Draw(false);
            }) { name = "angels_codex_authoring" };
            section.Add(authoring);
            var find = new Button(() => Action(() =>
            {
                string found = AngelsCodexNaming.FindExecutable();
                if (string.IsNullOrEmpty(found)) return "Codex was not found. Choose its installed codex.exe below, sign in through Codex, then test the connection.";
                _renameCodex = found; _codexConnected = false; _sortPathsReviewed = false; _codexConnection = "Codex found; connection not checked."; return _codexConnection;
            })) { text = "Find installed Codex", name = "angels_codex_find" };
            section.Add(find);
            section.Add(new Button(() => Action(() =>
            {
                string selected = EditorUtility.OpenFilePanel("Choose installed Codex application", Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "exe");
                if (string.IsNullOrEmpty(selected)) return "Codex selection cancelled.";
                _renameCodex = AngelsCodexNaming.ValidateExecutable(selected); _codexConnected = false; _sortPathsReviewed = false; _codexConnection = "Codex selected; connection not checked."; return _codexConnection;
            })) { text = "Choose Codex application", name = "angels_codex_choose" });
            var check = new Button(CheckCodexConnection) { text = "Test Codex connection", name = "angels_codex_check" };
            check.AddToClassList("angels-mutation"); section.Add(check);
            section.Add(Wrapped((_codexConnected ? "Complete — " : _codexChecking ? "Checking — " : "Incomplete — ") + _codexConnection));
            // Cache this explicit view-opening check: progress refreshes must not reread the GDD each frame.
            var projectStatus = new HelpBox((project.Ready ? "Information: last context check — " : "Warning: last context check — ") + project.Detail, project.Ready ? HelpBoxMessageType.Info : HelpBoxMessageType.Warning)
                { name = "angels_codex_project_context" };
            SetupOutline(projectStatus, project.Ready); section.Add(projectStatus);
            section.Add(new Button(() => { _codexProjectContext = AngelsCodexNaming.InspectProjectContext(); Refresh(); })
                { text = "Refresh project context", name = "angels_codex_context_refresh" });
            var help = new HelpBox("Information: Codex reads the local Commandments and your registered primary Game Design Document for project rules and vocabulary. Add optional notes for this import folder, such as 'Environment surface textures; retain Albedo or Normal only when evidence supports that map role.' The documents and preview are shared through your signed-in account and use its usage. Missing, invalid or changed context pauses naming for a fresh review. One request runs at a time, with a two-minute timeout and a limit of 128 pending imports.", HelpBoxMessageType.Info);
            help.style.borderLeftColor = ForgeEditorTheme.Text; section.Add(help);
            DrawAudioSetup(section);
            foreach (var element in section.Children()) element.style.marginBottom = 8;
        }
        /// <summary>Applies the setup outline appropriate to checking, complete or incomplete status.</summary>
        /// <param name="element">The setup panel receiving the outline.</param>
        /// <param name="complete">Whether readiness has been verified.</param>
        /// <param name="checking">Whether the connection check is still running.</param>
        private static void SetupOutline(VisualElement element, bool complete, bool checking = false)
        {
            var color = checking ? ForgeEditorTheme.Warning : complete ? ForgeEditorTheme.Green : ForgeEditorTheme.Error;
            element.style.borderLeftColor = element.style.borderRightColor = element.style.borderTopColor = element.style.borderBottomColor = color;
            element.style.borderLeftWidth = element.style.borderRightWidth = element.style.borderTopWidth = element.style.borderBottomWidth = 2;
            element.style.paddingLeft = element.style.paddingRight = element.style.paddingTop = element.style.paddingBottom = 12;
            element.style.marginBottom = 16;
        }
        /// <summary>Shows whether the required local destination folders exist and offers the owning folder workflow.</summary>
        /// <param name="parent">The owning organization panel.</param>
        private void DrawOrganizationDestination(VisualElement parent)
        {
            string[] folders = ForgeProjectLayout.Read(ProjectRoot);
            bool ready = folders.All(path => Directory.Exists(ForgeProjectPaths.SafePath(ProjectRoot, path)));
            var section = new Foldout { text = "2. Destination folders — " + (ready ? "Complete" : "Incomplete"), value = true, name = "angels_organization_destination", viewDataKey = "angels_destination" };
            section.AddToClassList("forge-card"); SetupOutline(section, ready);
            section.Add(Wrapped("Destination: Assets/_Project. Codex chooses registered asset kinds; Angels routes them into the matching existing type folder. Category is naming vocabulary, not a new folder."));
            section.Add(Wrapped(ready ? "Complete — approved folders exist." : "Incomplete — create the approved project folders before enabling organization."));
            section.Add(new Button(() => { _tool = 0; Refresh(); }) { text = "Open project folder setup" });
            parent.Add(section);
        }
        /// <summary>Runs the separately reviewed synthetic Codex connection check using this view's cancellation lifetime.</summary>
        private async void CheckCodexConnection()
        {
            if (Busy) return;
            try { _codexChecking = true; _codexConnected = false; _codexConnection = "Checking Codex connection…"; Refresh(); ShowResult(_codexConnection, false); var result = await AngelsCodexNaming.CheckConnectionAsync(_renameCodex, _lifetime.Token); _codexConnected = result.Connected; _codexConnection = result.Detail; ShowResult(_codexConnection, false); }
            catch (Exception error) { _codexConnection = error.Message; ShowResult(_codexConnection, true); }
            finally { _codexChecking = false; if (this != null) Refresh(); }
        }
    }
}

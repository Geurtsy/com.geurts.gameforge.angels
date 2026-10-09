// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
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

        private void DrawAutoSort()
        {
            var state = AngelsAutoSort.Inspect();
            var renameState = AngelsAutoRename.Inspect();
            if (!_renameDraftLoaded) { _renameCategory = renameState.Rules.Category; _renameImages = renameState.Rules.Images; _renameAudio = renameState.Rules.Audio;
                _renameSource = renameState.Rules.Source; _renameCodex = renameState.Rules.CodexExecutable; _renameContext = renameState.Rules.CodexContext; _renameDraftLoaded = true; }
            if (string.IsNullOrEmpty(_sortFolder)) { _sortFolder = state.Settings.SourceFolder; _sortRecursive = state.Settings.IncludeSubfolders; }
            var section = new Foldout { text = "Automatic imports: sorting and renaming" + (state.Paused || renameState.Paused ? " · ⚠ Warning: paused" : ""), value = true, viewDataKey = "angels_auto_sort" };
            section.AddToClassList("forge-card"); _content.Add(section);
            var instructions = new HelpBox("Information: choose a first-party import folder. Sorting and renaming are separate options sharing this scope. Each enablement reviews both saved options, records existing assets and drops pending work. Only future imports are eligible.", HelpBoxMessageType.Info);
            instructions.style.borderLeftColor = ForgeEditorTheme.Text; section.Add(instructions);
            string status = state.Settings.Enabled ? (state.Paused ? "Paused" : state.Active ? "Enabled" : "Waiting for Angels") : "Off";
            var statusBox = new HelpBox((state.Paused ? "Warning: " : "Information: ") + status + " — " + state.Detail +
                (state.Settings.Enabled ? "\nSaved source: " + state.Settings.SourceFolder + (state.Settings.IncludeSubfolders ? " (including subfolders)" : " (this folder only)") : ""), state.Paused ? HelpBoxMessageType.Warning : HelpBoxMessageType.Info) { name = "angels_auto_sort_status" };
            statusBox.style.borderLeftColor = state.Paused ? ForgeEditorTheme.Warning : ForgeEditorTheme.Border; section.Add(statusBox);
            var folder = new ObjectField("First-party source folder") { name = "angels_auto_sort_folder", objectType = typeof(DefaultAsset), allowSceneObjects = false, value = AssetDatabase.LoadAssetAtPath<DefaultAsset>(_sortFolder) };
            folder.RegisterValueChangedCallback(evt => { _sortFolder = evt.newValue ? AssetDatabase.GetAssetPath(evt.newValue) : ""; _sortFirstParty = false; _sortPathsReviewed = false; Refresh(); }); section.Add(folder);
            var children = new Toggle("Include subfolders") { value = _sortRecursive, name = "angels_auto_sort_recursive" };
            children.RegisterValueChangedCallback(evt => { _sortRecursive = evt.newValue; _sortFirstParty = false; _sortPathsReviewed = false; Refresh(); }); section.Add(children);
            var ownership = new Toggle("This folder contains first-party content") { value = _sortFirstParty, name = "angels_auto_sort_first_party" };
            ownership.RegisterValueChangedCallback(evt => _sortFirstParty = evt.newValue); section.Add(ownership);
            var paths = new Toggle("I reviewed string/name/path lookups and contracts") { value = _sortPathsReviewed, name = "angels_auto_sort_path_review" };
            paths.RegisterValueChangedCallback(evt => _sortPathsReviewed = evt.newValue); section.Add(paths);
            foreach (var control in new VisualElement[] { folder, children, ownership, paths }) control.style.marginBottom = 8;
            var warning = new HelpBox("Warning: save or close dirty/untitled scenes before imports are sorted. Vendor/generated/special folders and Addressables are excluded. Missing destinations and collisions are skipped. A failed or paused batch needs a new explicit review; earlier moves remain.", HelpBoxMessageType.Warning);
            warning.style.borderLeftColor = ForgeEditorTheme.Warning; section.Add(warning);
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
            DrawAutoRename(section, renameState);
            var recent = new Foldout { text = "Recent automatic-import results (" + state.RecentResults.Length + ")", value = false, viewDataKey = "angels_auto_sort_results" };
            foreach (string result in state.RecentResults) recent.Add(Wrapped(result));
            if (state.RecentResults.Length == 0) recent.Add(Wrapped("No automatic import outcomes recorded. Enabling never moves existing assets."));
            section.Add(recent);
        }

        private void DrawAutoRename(VisualElement parent, AngelsAutoRenameStatus state)
        {
            var section = new Foldout { text = "Automatic renaming" + (state.Paused ? " · ⚠ Warning: paused" : ""), value = true, viewDataKey = "angels_auto_rename" };
            section.style.marginTop = 16;
            parent.Add(section);
            string status = state.Enabled ? state.Paused ? "Paused" : state.Active ? "Enabled" : "Waiting for Angels" : "Off";
            var statusBox = new HelpBox((state.Paused ? "Warning: " : "Information: ") + status + " — " + state.Detail +
                (state.Enabled ? "\nSaved source: " + state.SourceFolder + (state.IncludeSubfolders ? " (including subfolders)" : " (this folder only)") +
                "\nSaved naming category: " + state.Rules.Category + "; images: " + state.Rules.Images + "; audio: " + state.Rules.Audio + "; naming source: " + state.Rules.Source : ""),
                state.Paused ? HelpBoxMessageType.Warning : HelpBoxMessageType.Info) { name = "angels_auto_rename_status" };
            statusBox.style.borderLeftColor = state.Paused ? ForgeEditorTheme.Warning : ForgeEditorTheme.Border; section.Add(statusBox);
            var information = new HelpBox("Information: names use TYPE_Category_Description. Choose your established category spelling. Example: brick wall.mat becomes MAT_Environment_BrickWall.mat. Compliant names retain their category. Prefabs, scripts, scenes, ambiguous names and collisions are skipped. Sorting can still organize an asset whose rename is skipped.", HelpBoxMessageType.Info);
            information.style.borderLeftColor = ForgeEditorTheme.Text; section.Add(information);
            var source = new EnumField("Choose descriptions using", _renameSource) { name = "angels_rename_source" };
            source.RegisterValueChangedCallback(evt => { _renameSource = (ANGELS_NAMING_SOURCE)evt.newValue; _sortPathsReviewed = false; Refresh(); });
            source.style.marginBottom = 8; section.Add(source);
            var category = new TextField("Naming category") { value = _renameCategory, name = "angels_auto_rename_category", isDelayed = true };
            category.RegisterValueChangedCallback(evt => { _renameCategory = evt.newValue; _sortPathsReviewed = false; Refresh(); }); section.Add(category);
            var images = new EnumField("Images in this scope", _renameImages) { name = "angels_auto_rename_images" };
            images.RegisterValueChangedCallback(evt => { _renameImages = (ANGELS_IMAGE_PURPOSE)evt.newValue; _sortPathsReviewed = false; Refresh(); }); section.Add(images);
            var audio = new EnumField("Audio in this scope", _renameAudio) { name = "angels_auto_rename_audio" };
            audio.RegisterValueChangedCallback(evt => { _renameAudio = (ANGELS_AUDIO_PURPOSE)evt.newValue; _sortPathsReviewed = false; Refresh(); }); section.Add(audio);
            foreach (var control in new VisualElement[] { category, images, audio }) control.style.marginBottom = 8;
            if (_renameSource == ANGELS_NAMING_SOURCE.CODEX) DrawCodexNaming(section);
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
        private AngelsRenameRules DraftRenameRules() => new AngelsRenameRules { Category = _renameCategory, Images = _renameImages, Audio = _renameAudio,
            Source = _renameSource, CodexExecutable = _renameCodex, CodexContext = _renameContext };
        private void DrawCodexNaming(VisualElement parent)
        {
            var section = new Foldout { text = "Codex connection and naming context", value = true, viewDataKey = "angels_codex_naming" };
            section.style.marginTop = 16; section.style.marginBottom = 16; parent.Add(section);
            var warning = new HelpBox("Warning: Codex receives a small image or material preview, original filename, limited metadata, category and the context below through your existing sign-in. This uses account usage. Confident suggestions apply automatically after your enablement review; uncertain names are skipped. Suggestions can still be mistaken. Audio and animation are excluded from Codex naming.", HelpBoxMessageType.Warning);
            warning.style.borderLeftColor = ForgeEditorTheme.Warning; section.Add(warning);
            var executable = new TextField("Codex application") { value = _renameCodex, isDelayed = true, name = "angels_codex_executable" };
            executable.RegisterValueChangedCallback(evt => { _renameCodex = evt.newValue; _sortPathsReviewed = false; _codexConnection = "Codex connection not checked."; Refresh(); }); section.Add(executable);
            var find = new Button(() => Action(() =>
            {
                string found = AngelsCodexNaming.FindExecutable();
                if (string.IsNullOrEmpty(found)) return "Codex was not found. Choose its installed codex.exe below, sign in through Codex, then test the connection.";
                _renameCodex = found; _sortPathsReviewed = false; _codexConnection = "Codex found; connection not checked."; return _codexConnection;
            })) { text = "Find installed Codex", name = "angels_codex_find" };
            section.Add(find);
            section.Add(new Button(() => Action(() =>
            {
                string selected = EditorUtility.OpenFilePanel("Choose installed Codex application", Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "exe");
                if (string.IsNullOrEmpty(selected)) return "Codex selection cancelled.";
                _renameCodex = AngelsCodexNaming.ValidateExecutable(selected); _sortPathsReviewed = false; _codexConnection = "Codex selected; connection not checked."; return _codexConnection;
            })) { text = "Choose Codex application", name = "angels_codex_choose" });
            var check = new Button(CheckCodexConnection) { text = "Test Codex connection", name = "angels_codex_check" };
            check.AddToClassList("angels-mutation"); section.Add(check);
            section.Add(Wrapped(_codexConnection));
            // Cache this explicit view-opening check: progress refreshes must not reread the GDD each frame.
            var project = _codexProjectContext ??= AngelsCodexNaming.InspectProjectContext();
            var projectStatus = new HelpBox((project.Ready ? "Information: last context check — " : "Warning: last context check — ") + project.Detail, project.Ready ? HelpBoxMessageType.Info : HelpBoxMessageType.Warning)
                { name = "angels_codex_project_context" };
            projectStatus.style.borderLeftColor = project.Ready ? ForgeEditorTheme.Text : ForgeEditorTheme.Warning; section.Add(projectStatus);
            section.Add(new Button(() => { _codexProjectContext = AngelsCodexNaming.InspectProjectContext(); Refresh(); })
                { text = "Refresh project context", name = "angels_codex_context_refresh" });
            var context = new TextField("Additional naming context (optional)") { value = _renameContext, multiline = true, isDelayed = true, maxLength = 2000, name = "angels_codex_context" };
            context.style.minHeight = 64;
            context.RegisterValueChangedCallback(evt => { _renameContext = evt.newValue; _sortPathsReviewed = false; Refresh(); }); section.Add(context);
            var help = new HelpBox("Information: Codex reads the local Commandments and your registered primary Game Design Document for project rules and vocabulary. Add optional notes for this import folder, such as 'Environment surface textures; retain Albedo or Normal only when evidence supports that map role.' The documents and preview are shared through your signed-in account and use its usage. Missing, invalid or changed context pauses naming for a fresh review. One request runs at a time, with a two-minute timeout and a limit of 128 pending imports.", HelpBoxMessageType.Info);
            help.style.borderLeftColor = ForgeEditorTheme.Text; section.Add(help);
            foreach (var element in section.Children()) element.style.marginBottom = 8;
        }
        private async void CheckCodexConnection()
        {
            if (Busy) return;
            try { _codexConnection = "Checking Codex connection…"; ShowResult(_codexConnection, false); var result = await AngelsCodexNaming.CheckConnectionAsync(_renameCodex, _lifetime.Token); _codexConnection = result.Detail; ShowResult(_codexConnection, false); }
            catch (Exception error) { _codexConnection = error.Message; ShowResult(_codexConnection, true); }
            finally { if (this != null) Refresh(); }
        }
    }
}

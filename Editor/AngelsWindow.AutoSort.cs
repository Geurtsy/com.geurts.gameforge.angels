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
        private bool _renameDraftLoaded;

        private void DrawAutoSort()
        {
            var state = AngelsAutoSort.Inspect();
            var renameState = AngelsAutoRename.Inspect();
            if (!_renameDraftLoaded) { _renameCategory = renameState.Rules.Category; _renameImages = renameState.Rules.Images; _renameAudio = renameState.Rules.Audio; _renameDraftLoaded = true; }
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
                "\nSaved naming category: " + state.Rules.Category + "; images: " + state.Rules.Images + "; audio: " + state.Rules.Audio : ""),
                state.Paused ? HelpBoxMessageType.Warning : HelpBoxMessageType.Info) { name = "angels_auto_rename_status" };
            statusBox.style.borderLeftColor = state.Paused ? ForgeEditorTheme.Warning : ForgeEditorTheme.Border; section.Add(statusBox);
            var information = new HelpBox("Information: names use TYPE_Category_Description. Choose your established category spelling. Example: brick wall.mat becomes MAT_Environment_BrickWall.mat. Compliant names retain their category. Prefabs, scripts, scenes, ambiguous names and collisions are skipped. Sorting can still organize an asset whose rename is skipped.", HelpBoxMessageType.Info);
            information.style.borderLeftColor = ForgeEditorTheme.Text; section.Add(information);
            var category = new TextField("Naming category") { value = _renameCategory, name = "angels_auto_rename_category", isDelayed = true };
            category.RegisterValueChangedCallback(evt => { _renameCategory = evt.newValue; _sortPathsReviewed = false; Refresh(); }); section.Add(category);
            var images = new EnumField("Images in this scope", _renameImages) { name = "angels_auto_rename_images" };
            images.RegisterValueChangedCallback(evt => { _renameImages = (ANGELS_IMAGE_PURPOSE)evt.newValue; _sortPathsReviewed = false; Refresh(); }); section.Add(images);
            var audio = new EnumField("Audio in this scope", _renameAudio) { name = "angels_auto_rename_audio" };
            audio.RegisterValueChangedCallback(evt => { _renameAudio = (ANGELS_AUDIO_PURPOSE)evt.newValue; _sortPathsReviewed = false; Refresh(); }); section.Add(audio);
            foreach (var control in new VisualElement[] { category, images, audio }) control.style.marginBottom = 8;
            var rules = new AngelsRenameRules { Category = _renameCategory, Images = _renameImages, Audio = _renameAudio };
            try { rules.Validate(); }
            catch (Exception error)
            {
                bool warning = state.Enabled || !string.IsNullOrEmpty(_renameCategory);
                var finding = new HelpBox((warning ? "Warning: " : "Information: ") + error.Message, warning ? HelpBoxMessageType.Warning : HelpBoxMessageType.Info);
                finding.style.borderLeftColor = warning ? ForgeEditorTheme.Warning : ForgeEditorTheme.Text; section.Add(finding);
                if (warning) section.text += " · ⚠ Warning: category required";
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
    }
}

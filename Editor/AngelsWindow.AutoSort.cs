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

        private void DrawAutoSort()
        {
            var state = AngelsAutoSort.Inspect();
            if (string.IsNullOrEmpty(_sortFolder)) { _sortFolder = state.Settings.SourceFolder; _sortRecursive = state.Settings.IncludeSubfolders; }
            var section = new Foldout { text = "Automatic sorting of new imports" + (state.Paused ? " · ⚠ Warning: paused" : ""), value = true, viewDataKey = "angels_auto_sort" };
            section.AddToClassList("forge-card"); _content.Add(section);
            var instructions = new HelpBox("Information: choose a first-party import folder and enable once. New supported imports are sorted into the existing project type folders. Existing assets and reimports stay in place; filenames stay unchanged.", HelpBoxMessageType.Info);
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
            var paths = new Toggle("I reviewed string/path loaders for this scope") { value = _sortPathsReviewed, name = "angels_auto_sort_path_review" };
            paths.RegisterValueChangedCallback(evt => _sortPathsReviewed = evt.newValue); section.Add(paths);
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
            var recent = new Foldout { text = "Recent auto-sort results (" + state.RecentResults.Length + ")", value = false, viewDataKey = "angels_auto_sort_results" };
            foreach (string result in state.RecentResults) recent.Add(Wrapped(result));
            if (state.RecentResults.Length == 0) recent.Add(Wrapped("No automatic import outcomes recorded. Enabling never moves existing assets."));
            section.Add(recent);
        }
    }
}

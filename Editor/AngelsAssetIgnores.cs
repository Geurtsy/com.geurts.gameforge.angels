// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Linq;
using Sirenix.OdinInspector;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Geurts.GameForge.Angels.Editor
{
    [Serializable]
    internal sealed class AngelsAssetIgnores
    {
        [FoldoutGroup("Ignore list", Expanded = true), BoxGroup("Ignore list/Folders"), ListDrawerSettings(DefaultExpandedState = true)]
        [Tooltip("Folders excluded recursively from both naming and organisation. Exclusions follow their Unity identity.")]
        [ValidateInput(nameof(ValidFolders), "Choose existing project folders; remove empty entries.")]
        public List<DefaultAsset> Folders = new List<DefaultAsset>();
        [FoldoutGroup("Ignore list", Expanded = true), BoxGroup("Ignore list/Individual assets"), ListDrawerSettings(DefaultExpandedState = true)]
        [Tooltip("Individual asset files excluded from both operations. Choose project assets, not scene objects.")]
        [AssetsOnly, ValidateInput(nameof(ValidAssets), "Choose individual project asset files; remove empty entries.")]
        public List<Object> Assets = new List<Object>();
        private bool ValidFolders() => Folders != null && Folders.All(folder => folder && AssetDatabase.IsValidFolder(AssetDatabase.GetAssetPath(folder)));
        private bool ValidAssets() => Assets != null && Assets.All(asset => asset && !string.IsNullOrEmpty(AssetDatabase.GetAssetPath(asset)) && !AssetDatabase.IsValidFolder(AssetDatabase.GetAssetPath(asset)));
        internal string[] Missing = Array.Empty<string>();
        internal static AngelsAssetIgnores Load()
        {
            var draft = new AngelsAssetIgnores(); var missing = new List<string>();
            foreach (string guid in AngelsAutoSort.ReadIgnores())
            {
                string path = AssetDatabase.GUIDToAssetPath(guid); var asset = AssetDatabase.LoadMainAssetAtPath(path);
                if (!asset) { missing.Add(guid); continue; }
                if (AssetDatabase.IsValidFolder(path)) draft.Folders.Add((DefaultAsset)asset); else draft.Assets.Add(asset);
            }
            draft.Missing = missing.ToArray(); return draft;
        }
        internal void Save()
        {
            if (Folders.Any(folder => !folder || !AssetDatabase.IsValidFolder(AssetDatabase.GetAssetPath(folder)))) throw new ArgumentException("Choose existing project folders in the folder ignore list.");
            if (Assets.Any(asset => !asset || string.IsNullOrEmpty(AssetDatabase.GetAssetPath(asset)) || AssetDatabase.IsValidFolder(AssetDatabase.GetAssetPath(asset)))) throw new ArgumentException("Choose project asset files in the individual asset list.");
            AngelsAutoSort.SaveIgnores(Folders.Cast<Object>().Concat(Assets).Select(asset => AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(asset))).Concat(Missing).Distinct().ToArray());
        }
    }
}

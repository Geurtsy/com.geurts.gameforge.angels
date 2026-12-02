// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Geurts.GameForge.Angels.Editor
{
    // Editable Odin authoring is hosted inside the shared themed Toolkit setup workflow.
    /// <summary>Holds editable Codex naming preferences and reports draft changes to the owner view.</summary>
    [Serializable]
    internal sealed class AngelsCodexSetup
    {
        [FoldoutGroup("Codex", Expanded = true), BoxGroup("Codex/Connection", ShowLabel = false)]
        [LabelText("Codex application"), Required, OnValueChanged(nameof(Edited))]
        [Tooltip("Choose the installed signed-in codex.exe, then use Test Codex connection below.")]
        public string Executable;

        [FoldoutGroup("Naming notes", Expanded = false), BoxGroup("Naming notes/Context", ShowLabel = false)]
        [LabelText("Additional context (optional)"), MultiLineProperty(4), OnValueChanged(nameof(Edited))]
        [Tooltip("Optional naming vocabulary. Commandments and the primary GDD are supplied automatically. At most 2000 readable characters.")]
        public string Notes;

        [NonSerialized] internal Action Changed;
        /// <summary>Notifies the owner after an unsaved Codex setting changes.</summary>
        internal void Edited() => Changed?.Invoke();
    }
}

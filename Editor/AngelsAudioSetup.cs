// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Geurts.GameForge.Angels.Editor
{
    /// <summary>Holds the visible opt-in audio setting and its transient change callback.</summary>
    [Serializable] internal sealed class AngelsAudioSetup
    {
        [FoldoutGroup("Audio analysis", Expanded = true), BoxGroup("Audio analysis/Connection", ShowLabel = false)]
        [LabelText("Analyse actual sound"), OnValueChanged(nameof(Edited))]
        [Tooltip("Use the separately billed OpenAI audio API before Codex naming. Requires an API key and explicit sharing review.")]
        public bool Enabled;
        [FoldoutGroup("Audio analysis"), BoxGroup("Audio analysis/Connection"), ShowInInspector, ReadOnly]
        [Tooltip("Text observations from this audio model are matched against the primary GDD by Codex.")]
        private string Model => AngelsAudioAnalysis.Model;
        [NonSerialized] internal Action Changed;
        /// <summary>Notifies the owning Angels setup window after the user changes the audio option.</summary>
        private void Edited() => Changed?.Invoke();
    }
}

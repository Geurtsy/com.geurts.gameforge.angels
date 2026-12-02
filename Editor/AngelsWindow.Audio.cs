// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Sirenix.OdinInspector.Editor;
using Geurts.GameForge.God.Editor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Geurts.GameForge.Angels.Editor
{
    public sealed partial class AngelsWindow
    {
        [SerializeField, Tooltip("Draft optional actual-sound analysis using the separately billed OpenAI audio API.")] private bool _analyseAudio;
        private string _audioCredentialIdentity = "", _audioKeyDraft = "", _audioConnection = "Audio connection not checked.";
        private bool _audioConnected, _audioChecking;
        private AngelsAudioStatus _audioStatus;
        private AngelsAudioSetup _audioDraft;
        private PropertyTree _audioTree;

        /// <summary>Shows optional audio setup, secure local key readiness and the distinct connection review.</summary>
        /// <param name="parent">The owning setup panel.</param>
        private void DrawAudioSetup(VisualElement parent)
        {
            _audioStatus ??= AngelsAudioAnalysis.Inspect();
            var section = new Foldout { text = "Audio analysis (optional) — " + (!_analyseAudio ? "Off" : _audioConnected ? "Complete" : _audioChecking ? "Checking" : "Incomplete"),
                value = _analyseAudio, name = "angels_audio_setup", viewDataKey = "angels_audio_setup" };
            SetupOutline(section, _audioConnected, _audioChecking); parent.Add(section);
            if (!_analyseAudio) section.style.borderLeftColor = section.style.borderRightColor = section.style.borderTopColor = section.style.borderBottomColor = ForgeEditorTheme.Border;
            _audioDraft ??= new AngelsAudioSetup(); _audioDraft.Enabled = _analyseAudio;
            _audioDraft.Changed = () => { _analyseAudio = _audioDraft.Enabled; _audioCredentialIdentity = AngelsAudioAnalysis.Inspect().CredentialIdentity; _sortPathsReviewed = false; ScheduleRefresh(); };
            _audioTree ??= PropertyTree.Create(_audioDraft);
            section.Add(new IMGUIContainer(() => { _theme ??= new ForgeEditorTheme(); using (_theme.Scope()) _audioTree?.Draw(false); }) { name = "angels_audio_authoring" });
            section.Add(Wrapped(AngelsAudioAnalysis.Sharing));
            section.Add(Wrapped("Setup: create an OpenAI API key with API billing enabled, paste it below, save securely, test the audio connection, then review Renaming enablement. Key storage is per Windows user, outside the project. No key is passed to Codex."));
            var key = new TextField("OpenAI API key") { name = "angels_audio_api_key", isPasswordField = true, value = _audioKeyDraft };
            key.RegisterValueChangedCallback(evt => _audioKeyDraft = evt.newValue); section.Add(key);
            var save = new Button(() => Action(() =>
            {
                string entered = _audioKeyDraft; _audioKeyDraft = ""; key.SetValueWithoutNotify("");
                _audioConnected = false; _sortPathsReviewed = false;
                _audioCredentialIdentity = AngelsAudioAnalysis.SaveApiKey(entered); _audioStatus = AngelsAudioAnalysis.Inspect(); _audioConnection = "Key saved; audio connection not checked."; return _audioConnection;
            })) { text = "Save key securely", name = "angels_audio_save_key" }; save.AddToClassList("angels-mutation"); section.Add(save);
            var forget = new Button(() => Action(() =>
            {
                AngelsAudioAnalysis.ForgetApiKey(); _audioKeyDraft = ""; _audioCredentialIdentity = ""; _audioStatus = AngelsAudioAnalysis.Inspect(); _audioConnected = false;
                _sortPathsReviewed = false; _audioConnection = "API key removed. Audio analysis needs setup."; return _audioConnection;
            })) { text = "Remove saved key", name = "angels_audio_forget_key" }; forget.AddToClassList("angels-mutation"); section.Add(forget);
            var check = new Button(CheckAudioConnection) { text = "Test audio connection", name = "angels_audio_check" }; check.AddToClassList("angels-mutation"); section.Add(check);
            var progress = new ProgressBar { name = "angels_audio_connection_progress", title = _audioChecking ? "Checking audio connection…" : _audioConnected ? "100% — verified" : "0% — not verified", value = _audioConnected ? 100 : 0 };
            foreach (string className in new[] { "unity-progress-bar__container", "unity-progress-bar__background", "unity-progress-bar__progress" })
            { var part = progress.Q(className: className); if (part != null) { part.style.height = 40; part.style.minHeight = 40; } }
            var fill = progress.Q(className: "unity-progress-bar__progress"); if (fill != null) fill.style.backgroundColor = _audioConnected ? ForgeEditorTheme.Green : ForgeEditorTheme.Border;
            var title = progress.Q(className: "unity-progress-bar__title"); if (title != null) { title.style.height = 40; title.style.fontSize = 14; title.style.unityTextAlign = TextAnchor.MiddleCenter; title.style.color = _audioConnected ? ForgeEditorTheme.Background : ForgeEditorTheme.Text; }
            progress.style.height = 40; progress.style.minHeight = 40; section.Add(progress);
            section.Add(Wrapped(_audioStatus.Detail + "\n" + _audioConnection));
            section.Add(new Button(() => { _audioStatus = AngelsAudioAnalysis.Inspect(); _audioCredentialIdentity = _audioStatus.CredentialIdentity; _audioConnected = false; _sortPathsReviewed = false; Refresh(); })
                { text = "Refresh audio key status", name = "angels_audio_refresh" });
        }
        /// <summary>Runs the separately reviewed synthetic audio request and reports the connection outcome.</summary>
        private async void CheckAudioConnection()
        {
            if (Busy) return;
            try
            {
                _audioChecking = true; _audioConnected = false; _audioConnection = "Checking actual audio connection…"; Refresh();
                var result = await AngelsAudioAnalysis.CheckConnectionAsync(_lifetime.Token); _audioConnected = result.Connected;
                _audioStatus = AngelsAudioAnalysis.Inspect(); _audioCredentialIdentity = _audioStatus.CredentialIdentity; _audioConnection = result.Detail; ShowResult(result.Detail, false);
            }
            catch (Exception error) { _audioConnection = error.Message; ShowResult(_audioConnection, true); }
            finally { _audioChecking = false; if (this != null) Refresh(); }
        }
    }
}

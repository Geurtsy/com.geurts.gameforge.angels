// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.

using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

using Geurts.GameForge.God.Editor;

namespace Geurts.GameForge.Angels.Editor
{
    /// <summary>Owns the cancel-default modal for explicit Codex guide installation.</summary>
    internal sealed class CodexGuideConfirmation : EditorWindow
    {
        private string _message;
        private bool _confirmed;
        private bool _preserving;
        internal static Action<CodexGuideConfirmation> OpenedForTests;

        /// <summary>Requests approval of the full selected-folder guide replacement.</summary>
        /// <param name="message">Exact destination, entry point and overwrite scope.</param>
        /// <returns>True after the explicit install action.</returns>
        internal static bool Confirm(string message)
            => ShowConfirmation(message, false);

        /// <summary>Requests approval to merge the portable managed block into the selected root guide.</summary>
        /// <param name="message">Exact root target, relative route and preservation scope.</param>
        /// <returns>True after the explicit managed-block action.</returns>
        internal static bool ConfirmPortable(string message)
            => ShowConfirmation(message, true);

        /// <summary>Opens the owned modal and returns the final explicit review decision.</summary>
        /// <param name="message">Review text shown in the scrollable warning.</param>
        /// <param name="preserving">Whether the action merges the managed block instead of replacing the selected guide.</param>
        /// <returns>True when the user selected the corresponding install button.</returns>
        private static bool ShowConfirmation(string message, bool preserving)
        {
            CodexGuideConfirmation window = CreateInstance<CodexGuideConfirmation>();
            window._message = message;
            window._preserving = preserving;
            window.titleContent = new GUIContent("Confirm Codex Guide Installation");
            window.minSize = new Vector2(580f, 280f);
            ForgeEditorTheme.SetInitialSize(window, window.minSize);
            window.ShowModalUtility();
            return window._confirmed;
        }

        /// <summary>Builds the themed modal and directs keyboard cancellation to the existing deferred close.</summary>
        private void CreateGUI()
        {
            VisualElement root = rootVisualElement;
            ForgeEditorTheme.ApplyToolkit(root);
            root.style.paddingTop = root.style.paddingBottom = 12f;
            root.style.paddingLeft = root.style.paddingRight = 12f;
            var heading = new Label("Install Codex guide");
            heading.AddToClassList("forge-header");
            root.Add(heading);
            // Long user-selected paths can scroll while the confirmation buttons remain visible.
            ScrollView message = new ScrollView();
            message.style.flexGrow = 1f;
            var warning = new HelpBox("Warning · " + _message, HelpBoxMessageType.Warning);
            warning.AddToClassList("forge-warning");
            message.Add(warning);
            root.Add(message);

            VisualElement buttons = new VisualElement();
            buttons.style.flexDirection = FlexDirection.Row;
            buttons.style.justifyContent = Justify.FlexEnd;
            buttons.style.marginTop = 12f;
            buttons.style.flexShrink = 0f;
            Button cancel = new Button(() => root.schedule.Execute(Close)) { text = "Cancel", name = "cancel-install" };
            Button install = new Button(() =>
            {
                _confirmed = true;
                root.schedule.Execute(Close);
            }) { text = _preserving ? "Install managed block" : "Install and Overwrite", name = "confirm-install" };
            install.AddToClassList("forge-danger");
            cancel.style.minWidth = 100f;
            install.style.minWidth = 170f;
            buttons.Add(cancel);
            buttons.Add(install);
            root.Add(buttons);

            // Enter, Escape, and closing the window decline; installation requires an explicit choice.
            root.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode == KeyCode.Escape || evt.keyCode == KeyCode.Return ||
                    evt.keyCode == KeyCode.KeypadEnter)
                {
                    evt.StopImmediatePropagation();
                    root.schedule.Execute(Close);
                }
            }, TrickleDown.TrickleDown);
            cancel.schedule.Execute(cancel.Focus);
            root.schedule.Execute(() => OpenedForTests?.Invoke(this)).StartingIn(100);
        }
    }
}

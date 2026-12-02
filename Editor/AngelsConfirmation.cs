// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.

using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

using Geurts.GameForge.God.Editor;

namespace Geurts.GameForge.Angels.Editor
{
    /// <summary>Presents one cancel-default review for the exact effects of an Angels action.</summary>
    internal sealed class AngelsConfirmation : EditorWindow
    {
        private string _message;
        private string _heading;
        private bool _confirmed;
        private bool _batchReview;
        internal static Action<AngelsConfirmation> OpenedForTests;

        /// <summary>Closes an owned modal test view when a native modal is active.</summary>
        internal void DismissForTests() { if (!_batchReview) Close(); }

        /// <summary>Collects one explicit decision about the specified action and its effects.</summary>
        /// <param name="heading">The action to review.</param>
        /// <param name="message">The exact proposed effects and limits.</param>
        /// <returns>Whether the action was explicitly accepted.</returns>
        internal static bool Confirm(string heading, string message)
        {
            AngelsConfirmation window = CreateInstance<AngelsConfirmation>();
            window._message = message; window._heading = heading;
            window.titleContent = new GUIContent(heading);
            window.minSize = new Vector2(580f, 280f);
            ForgeEditorTheme.SetInitialSize(window, window.minSize);
            // In batch policy tests, the injected driver reads the same review tree and
            // supplies the decision. Native modal input is a separate acceptance check.
            // Closing a native modal from a scheduled test callback can dispose its
            // layout configuration during Unity's repaint and emit engine exceptions.
            if (Application.isBatchMode && OpenedForTests != null)
            {
                try
                {
                    window._batchReview = true;
                    window.CreateGUI();
                    OpenedForTests(window);
                    return window._confirmed;
                }
                finally { if (window) DestroyImmediate(window); }
            }
            window.ShowModalUtility();
            return window._confirmed;
        }

        /// <summary>Builds the review text and cancel-default controls while keeping long effects scrollable.</summary>
        private void CreateGUI()
        {
            VisualElement root = rootVisualElement;
            ForgeEditorTheme.ApplyToolkit(root);
            root.style.paddingTop = root.style.paddingBottom = 12f;
            root.style.paddingLeft = root.style.paddingRight = 12f;
            var heading = new Label(_heading);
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
            }) { text = "Apply reviewed action", name = "confirm-install" };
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

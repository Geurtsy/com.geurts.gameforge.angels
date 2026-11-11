// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Geurts.GameForge.Angels.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Geurts.GameForge.Angels.Tests
{
    /// <summary>Runs native picker and rendered owner checks only on an unselected, task-owned Windows desktop.</summary>
    public sealed class GameDesignPickerAcceptance
    {
        private const string EvidenceFolder = "C:/gf-gdd-work/native-acceptance";
        private const int Cancelled = unchecked((int)0x800704C7);
        private delegate void TimerCallback(IntPtr window, uint message, UIntPtr timer, uint time);
        private delegate bool WindowCallback(IntPtr window, IntPtr parameter);

        /// <summary>Accepts real native multiple/single-file selections or cancels the actual production picker.</summary>
        /// <param name="selection">The distinct native selection boundary exercised in this isolated fixture.</param>
        [TestCase("multiple"), TestCase("single"), TestCase("cancel")]
        public void NativePickerReturnsSelectedFilesAndCancellation(string selection)
        {
            RequireIsolatedDesktop();
            Directory.CreateDirectory(EvidenceFolder);
            string folder = Path.Combine(EvidenceFolder, "Selected sources");
            Directory.CreateDirectory(folder);
            string[] selected = { Path.Combine(folder, "Overview 世界.md"), Path.Combine(folder, "Combat notes.md") };
            foreach (string path in selected) File.WriteAllText(path, "# Explicit native picker fixture\r\n");
            uint started = 0;
            UIntPtr timer = UIntPtr.Zero;
            bool sent = false, timedOut = false;
            string failure = null;
            GameDesignFilePicker.IFileOpenDialog active = null;
            // The native modal loop dispatches this timer on its own Editor thread. No global mouse,
            // keyboard, focus or desktop switch is used; messages target this owned test dialog only.
            TimerCallback callback = (window, message, identifier, time) =>
            {
                try
                {
                    ((IOleWindow)active).GetWindow(out IntPtr handle);
                    if (handle == IntPtr.Zero || !IsWindowVisible(handle)) return;
                    if (!sent)
                    {
                        Capture(handle, Path.Combine(EvidenceFolder, "picker-" + selection + ".bmp"));
                        sent = true;
                        PostMessage(handle, selection == "cancel" ? 0x10u : 0x111u, new IntPtr(1), IntPtr.Zero);
                    }
                    else if (unchecked(time - started) > 10000)
                    {
                        timedOut = true;
                        active.Close(Cancelled);
                    }
                }
                catch (Exception error) { failure = error.ToString(); active?.Close(Cancelled); }
            };
            try
            {
                GameDesignFilePicker.BeforeShowForTests = dialog =>
                {
                    active = dialog;
                    if (selection != "cancel") dialog.SetFileName(string.Join(" ", selected.Take(selection == "single" ? 1 : 2).Select(path => "\"" + path + "\"")));
                    started = GetTickCount();
                    timer = SetTimer(IntPtr.Zero, UIntPtr.Zero, 250, callback);
                    Assert.That(timer, Is.Not.EqualTo(UIntPtr.Zero));
                };
                string[] actual = GameDesignFilePicker.Open(folder);
                Assert.That(failure, Is.Null, failure);
                Assert.That(timedOut, Is.False, "The native dialog did not accept its explicit selection.");
                Assert.That(sent, Is.True);
                Assert.That(actual, Is.EquivalentTo(selection == "cancel" ? Array.Empty<string>() : selected.Take(selection == "single" ? 1 : 2)));
            }
            finally
            {
                if (timer != UIntPtr.Zero) KillTimer(IntPtr.Zero, timer);
                GameDesignFilePicker.BeforeShowForTests = null;
                GC.KeepAlive(callback);
            }
        }

        /// <summary>Renders the real design workflow at its normal and minimum widths and records native pixels and control geometry.</summary>
        [UnityTest]
        public IEnumerator GameDesignWorkflowRendersAtNormalAndNarrowWidths()
        {
            RequireIsolatedDesktop();
            Directory.CreateDirectory(EvidenceFolder);
            AngelsWindow.OpenTool(5);
            var window = Resources.FindObjectsOfTypeAll<AngelsWindow>().Single();
            try
            {
                foreach (int width in new[] { 1000, 540 })
                {
                    window.position = new Rect(20, 20, width, 760);
                    window.Repaint();
                    yield return null;
                    yield return new WaitForSecondsRealtime(1);
                    var button = window.rootVisualElement.Q<Button>("import-game-design");
                    Assert.That(button, Is.Not.Null);
                    Assert.That(button.text, Is.EqualTo("Add Markdown files to queue"));
                    Assert.That(button.worldBound.width, Is.GreaterThan(250));
                    Assert.That(button.worldBound.height, Is.GreaterThan(15));
                    Assert.That(window.rootVisualElement.Q<Button>("import-game-design-batch"), Is.Not.Null);
                    string image = Path.Combine(EvidenceFolder, "workflow-" + width + ".bmp");
                    bool captured = false;
                    WindowCallback capture = (handle, parameter) =>
                    {
                        var title = new StringBuilder(256);
                        GetWindowText(handle, title, title.Capacity);
                        if (title.ToString().Contains("Forge Angels")) { Capture(handle, image); captured = true; }
                        return true;
                    };
                    EnumThreadWindows(GetCurrentThreadId(), capture, IntPtr.Zero);
                    GC.KeepAlive(capture);
                    Assert.That(captured, Is.True, "The real owner window was not captured.");
                    File.WriteAllText(Path.Combine(EvidenceFolder, "workflow-" + width + ".txt"), "Button: " + button.worldBound + "\r\nRoot: " + window.rootVisualElement.worldBound + "\r\n");
                }
            }
            finally { window.Close(); }
        }

        /// <summary>Refuses native modal work on the user's input desktop.</summary>
        private static void RequireIsolatedDesktop()
        {
            var name = new StringBuilder(256);
            Assert.That(GetUserObjectInformation(GetThreadDesktop(GetCurrentThreadId()), 2, name, 512, out _), Is.True);
            Assert.That(name.ToString(), Does.StartWith("GeurtsForegroundValidation_"));
        }

        /// <summary>Captures one owned native window without reading or activating the user's desktop.</summary>
        private static void Capture(IntPtr window, string path)
        {
            Assert.That(GetWindowRect(window, out NativeRectangle rectangle), Is.True);
            int width = rectangle.Right - rectangle.Left, height = rectangle.Bottom - rectangle.Top;
            IntPtr source = GetWindowDC(window), memory = CreateCompatibleDC(source), bitmap = CreateCompatibleBitmap(source, width, height);
            IntPtr previous = SelectObject(memory, bitmap);
            try
            {
                Assert.That(PrintWindow(window, memory, 2), Is.True);
                var information = new BitmapInformation { Size = 40, Width = width, Height = -height, Planes = 1, Bits = 32 };
                byte[] pixels = new byte[checked(width * height * 4)];
                Assert.That(GetDIBits(memory, bitmap, 0, (uint)height, pixels, ref information, 0), Is.EqualTo(height));
                using (var output = new BinaryWriter(File.Create(path)))
                {
                    output.Write((ushort)0x4d42); output.Write(54 + pixels.Length); output.Write(0); output.Write(54);
                    output.Write(40); output.Write(width); output.Write(-height); output.Write((ushort)1); output.Write((ushort)32);
                    output.Write(0); output.Write(pixels.Length); output.Write(0); output.Write(0); output.Write(0); output.Write(0); output.Write(pixels);
                }
            }
            finally { SelectObject(memory, previous); DeleteObject(bitmap); DeleteDC(memory); ReleaseDC(window, source); }
        }

        /// <summary>Native window bounds used only for owned fixture captures.</summary>
        [StructLayout(LayoutKind.Sequential)] private struct NativeRectangle { public int Left, Top, Right, Bottom; }
        /// <summary>BITMAPINFOHEADER layout for a top-down 32-bit fixture capture.</summary>
        [StructLayout(LayoutKind.Sequential)] private struct BitmapInformation
        {
            public uint Size; public int Width, Height; public ushort Planes, Bits;
            public uint Compression, ImageSize; public int HorizontalResolution, VerticalResolution; public uint Colors, ImportantColors;
        }
        [ComImport, Guid("00000114-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IOleWindow
        {
            /// <summary>Reads the native dialog handle after modal creation.</summary>
            void GetWindow(out IntPtr window);
            /// <summary>Retains the unused native context-help slot.</summary>
            void ContextSensitiveHelp([MarshalAs(UnmanagedType.Bool)] bool enter);
        }
        /// <summary>Reads the current native thread identity.</summary>
        [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
        /// <summary>Reads a monotonic native timer value.</summary>
        [DllImport("kernel32.dll")] private static extern uint GetTickCount();
        /// <summary>Reads the calling thread's desktop without switching it.</summary>
        [DllImport("user32.dll")] private static extern IntPtr GetThreadDesktop(uint thread);
        /// <summary>Reads the desktop's native name.</summary>
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool GetUserObjectInformation(IntPtr handle, int index, StringBuilder name, uint length, out uint needed);
        /// <summary>Schedules callbacks inside the owned modal message loop.</summary>
        [DllImport("user32.dll")] private static extern UIntPtr SetTimer(IntPtr window, UIntPtr identifier, uint milliseconds, TimerCallback callback);
        /// <summary>Removes the owned modal-loop timer.</summary>
        [DllImport("user32.dll")] private static extern bool KillTimer(IntPtr window, UIntPtr identifier);
        /// <summary>Posts an accept or close command only to the owned fixture dialog.</summary>
        [DllImport("user32.dll")] private static extern bool PostMessage(IntPtr window, uint message, IntPtr parameter, IntPtr data);
        /// <summary>Checks visibility of the owned native dialog.</summary>
        [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr window);
        /// <summary>Enumerates windows of the current isolated Editor thread only.</summary>
        [DllImport("user32.dll")] private static extern bool EnumThreadWindows(uint thread, WindowCallback callback, IntPtr parameter);
        /// <summary>Reads a fixture window title.</summary>
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr window, StringBuilder title, int maximum);
        /// <summary>Reads fixture window bounds.</summary>
        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr window, out NativeRectangle rectangle);
        /// <summary>Acquires a fixture window drawing context.</summary>
        [DllImport("user32.dll")] private static extern IntPtr GetWindowDC(IntPtr window);
        /// <summary>Releases the fixture drawing context.</summary>
        [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr window, IntPtr context);
        /// <summary>Renders the owned native window into the capture context.</summary>
        [DllImport("user32.dll")] private static extern bool PrintWindow(IntPtr window, IntPtr context, uint flags);
        /// <summary>Creates a private capture context.</summary>
        [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleDC(IntPtr context);
        /// <summary>Creates an owned capture bitmap.</summary>
        [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleBitmap(IntPtr context, int width, int height);
        /// <summary>Selects or restores the capture bitmap.</summary>
        [DllImport("gdi32.dll")] private static extern IntPtr SelectObject(IntPtr context, IntPtr value);
        /// <summary>Releases the owned capture bitmap.</summary>
        [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr value);
        /// <summary>Releases the owned capture context.</summary>
        [DllImport("gdi32.dll")] private static extern bool DeleteDC(IntPtr context);
        /// <summary>Reads captured pixels into the fixture evidence buffer.</summary>
        [DllImport("gdi32.dll")] private static extern int GetDIBits(IntPtr context, IntPtr bitmap, uint first, uint count, byte[] pixels, ref BitmapInformation information, uint use);
    }
}

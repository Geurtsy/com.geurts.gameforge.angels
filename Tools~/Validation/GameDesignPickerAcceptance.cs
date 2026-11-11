// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Geurts.GameForge.Angels.Editor;
using NUnit.Framework;

namespace Geurts.GameForge.Angels.Tests
{
    /// <summary>Runs native picker functional checks only on an unselected, task-owned Windows desktop.</summary>
    public sealed class GameDesignPickerAcceptance
    {
        private const string EvidenceFolder = "C:/gf-gdd-work/native-acceptance";
        private const int Cancelled = unchecked((int)0x800704C7);
        private delegate void TimerCallback(IntPtr window, uint message, UIntPtr timer, uint time);

        /// <summary>Accepts real native multiple/single-file selections or cancels the actual production picker.</summary>
        /// <param name="selection">The distinct native selection boundary exercised in this isolated fixture.</param>
        [TestCase("multiple"), TestCase("single"), TestCase("cancel")]
        public void NativePickerReturnsSelectedFilesAndCancellation(string selection)
        {
            RequireIsolatedDesktop();
            Directory.CreateDirectory(EvidenceFolder);
            string folder = Path.Combine(EvidenceFolder, "Selected sources");
            Directory.CreateDirectory(folder);
            string[] selected = { Path.GetFullPath(Path.Combine(folder, "Overview 世界.md")), Path.GetFullPath(Path.Combine(folder, "Combat notes.md")) };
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

        /// <summary>Refuses native modal work on the user's input desktop.</summary>
        private static void RequireIsolatedDesktop()
        {
            var name = new StringBuilder(256);
            Assert.That(GetUserObjectInformation(GetThreadDesktop(GetCurrentThreadId()), 2, name, 512, out _), Is.True);
            Assert.That(name.ToString(), Does.StartWith("GeurtsForegroundValidation_"));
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
    }
}

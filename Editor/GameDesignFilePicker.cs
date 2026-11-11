// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Runtime.InteropServices;

namespace Geurts.GameForge.Angels.Editor
{
    /// <summary>Selects explicit Markdown sources through the Windows multi-file dialog without importing them.</summary>
    internal static class GameDesignFilePicker
    {
#if UNITY_EDITOR_WIN
        private const int Cancelled = unchecked((int)0x800704C7);
        private const uint FileSystemPath = 0x80058000;
        // Preserve the working directory, require existing filesystem files and allow multiple selection.
        // Do not dereference shortcuts or add selected design sources to Windows Recent.
        internal const uint RequiredOptions = 0x8 | 0x40 | 0x200 | 0x800 | 0x1000 | 0x100000 | 0x2000000;
        internal static Action<IFileOpenDialog> BeforeShowForTests = null;

        /// <summary>Returns all explicitly selected filesystem paths, or an empty array on cancellation; changes no files.</summary>
        /// <param name="initialDirectory">The existing project directory shown initially.</param>
        /// <returns>Explicit source paths awaiting queue validation and review.</returns>
        internal static string[] Open(string initialDirectory)
        {
            var dialog = (IFileOpenDialog)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("DC1C5A9C-E88A-4DDE-A5A1-60F82A20AEF7")));
            IShellItem folder = null;
            IShellItemArray results = null;
            try
            {
                Configure(dialog);
                Guid identity = typeof(IShellItem).GUID;
                // Unity supplies forward-slash paths; the Windows Shell parser expects its native form.
                string directory = Path.GetFullPath(initialDirectory);
                Marshal.ThrowExceptionForHR(CreateShellItem(directory, IntPtr.Zero, ref identity, out folder));
                dialog.SetFolder(folder);
                BeforeShowForTests?.Invoke(dialog);
                int outcome = dialog.Show(GetActiveWindow());
                if (outcome == Cancelled) return Array.Empty<string>();
                Marshal.ThrowExceptionForHR(outcome);
                dialog.GetResults(out results);
                results.GetCount(out uint count);
                var paths = new string[count];
                for (uint index = 0; index < count; index++)
                {
                    results.GetItemAt(index, out IShellItem item);
                    try { item.GetDisplayName(FileSystemPath, out paths[index]); }
                    finally { Marshal.ReleaseComObject(item); }
                }
                return paths;
            }
            finally
            {
                if (results != null) Marshal.ReleaseComObject(results);
                if (folder != null) Marshal.ReleaseComObject(folder);
                Marshal.ReleaseComObject(dialog);
            }
        }

        /// <summary>Configures multi-selection and the Markdown filter before any modal display.</summary>
        /// <param name="dialog">The owned Windows file dialog.</param>
        internal static void Configure(IFileOpenDialog dialog)
        {
            dialog.GetOptions(out uint options);
            dialog.SetOptions(options | RequiredOptions);
            dialog.SetFileTypes(1, new[] { new FileFilter { Name = "Markdown documents (*.md)", Pattern = "*.md" } });
            dialog.SetFileTypeIndex(1);
            dialog.SetTitle("Add Game Design Documents (.md)");
            dialog.SetOkButtonLabel("Add to queue");
        }

        /// <summary>Reads the calling thread's active window to retain Editor ownership of the picker.</summary>
        [DllImport("user32.dll")]
        private static extern IntPtr GetActiveWindow();
        /// <summary>Resolves the explicit initial directory into a native Shell item.</summary>
        [DllImport("shell32.dll", CharSet = CharSet.Unicode, EntryPoint = "SHCreateItemFromParsingName", PreserveSig = true)]
        private static extern int CreateShellItem(string path, IntPtr context, ref Guid identity, out IShellItem item);

        /// <summary>Native COMDLG_FILTERSPEC layout for the Markdown-only filter.</summary>
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        internal struct FileFilter
        {
            [MarshalAs(UnmanagedType.LPWStr)] internal string Name;
            [MarshalAs(UnmanagedType.LPWStr)] internal string Pattern;
        }

        // Preserve all inherited COM slots in SDK order, including unused methods.
        [ComImport, Guid("D57C7288-D4AD-4768-BE02-9D969532D960"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        internal interface IFileOpenDialog
        {
            /// <summary>Displays the owned dialog and returns its HRESULT, including cancellation.</summary>
            [PreserveSig] int Show(IntPtr owner);
            /// <summary>Sets the available filename filters.</summary>
            void SetFileTypes(uint count, [MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 0)] FileFilter[] filters);
            /// <summary>Selects a filter by its one-based index.</summary>
            void SetFileTypeIndex(uint index);
            /// <summary>Reads the selected filter index.</summary>
            void GetFileTypeIndex(out uint index);
            /// <summary>Registers native dialog events.</summary>
            void Advise(IntPtr events, out uint cookie);
            /// <summary>Removes native dialog event registration.</summary>
            void Unadvise(uint cookie);
            /// <summary>Sets native dialog behavior flags.</summary>
            void SetOptions(uint options);
            /// <summary>Reads native dialog behavior flags.</summary>
            void GetOptions(out uint options);
            /// <summary>Sets the fallback starting folder.</summary>
            void SetDefaultFolder(IShellItem folder);
            /// <summary>Sets the explicit starting folder.</summary>
            void SetFolder(IShellItem folder);
            /// <summary>Reads the current folder.</summary>
            void GetFolder(out IShellItem folder);
            /// <summary>Reads the current single selection.</summary>
            void GetCurrentSelection(out IShellItem item);
            /// <summary>Sets the filename edit text.</summary>
            void SetFileName([MarshalAs(UnmanagedType.LPWStr)] string name);
            /// <summary>Reads the filename edit text.</summary>
            void GetFileName([MarshalAs(UnmanagedType.LPWStr)] out string name);
            /// <summary>Sets the window title.</summary>
            void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string title);
            /// <summary>Sets the affirmative action label.</summary>
            void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string label);
            /// <summary>Sets the filename field label.</summary>
            void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)] string label);
            /// <summary>Reads a single accepted result.</summary>
            void GetResult(out IShellItem item);
            /// <summary>Adds a native folder shortcut.</summary>
            void AddPlace(IShellItem item, uint location);
            /// <summary>Sets the native default extension.</summary>
            void SetDefaultExtension([MarshalAs(UnmanagedType.LPWStr)] string extension);
            /// <summary>Closes a displayed dialog with the specified HRESULT.</summary>
            void Close(int outcome);
            /// <summary>Associates persisted dialog state with a client identity.</summary>
            void SetClientGuid(ref Guid identity);
            /// <summary>Clears persisted client dialog state.</summary>
            void ClearClientData();
            /// <summary>Sets the native filter callback.</summary>
            void SetFilter(IntPtr filter);
            /// <summary>Reads every accepted selection.</summary>
            void GetResults(out IShellItemArray results);
            /// <summary>Reads pending selections before acceptance.</summary>
            void GetSelectedItems(out IShellItemArray items);
        }

        [ComImport, Guid("B63EA76D-1F85-456F-A19C-48159EFA858B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        internal interface IShellItemArray
        {
            /// <summary>Binds the array to a native handler.</summary>
            void BindToHandler(IntPtr context, ref Guid handler, ref Guid identity, out IntPtr result);
            /// <summary>Reads a native property store.</summary>
            void GetPropertyStore(uint flags, ref Guid identity, out IntPtr store);
            /// <summary>Reads native property descriptions.</summary>
            void GetPropertyDescriptionList(IntPtr key, ref Guid identity, out IntPtr descriptions);
            /// <summary>Reads combined native attributes.</summary>
            void GetAttributes(uint flags, uint mask, out uint attributes);
            /// <summary>Reads the selected file count.</summary>
            void GetCount(out uint count);
            /// <summary>Reads one selected file by index.</summary>
            void GetItemAt(uint index, out IShellItem item);
            /// <summary>Reads the native item enumerator.</summary>
            void EnumItems(out IntPtr enumerator);
        }

        [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        internal interface IShellItem
        {
            /// <summary>Binds this item to a native handler.</summary>
            void BindToHandler(IntPtr context, ref Guid handler, ref Guid identity, out IntPtr result);
            /// <summary>Reads the parent item.</summary>
            void GetParent(out IShellItem parent);
            /// <summary>Reads a native name; COM marshalling releases the returned native string.</summary>
            void GetDisplayName(uint kind, [MarshalAs(UnmanagedType.LPWStr)] out string name);
            /// <summary>Reads native item attributes.</summary>
            void GetAttributes(uint mask, out uint attributes);
            /// <summary>Compares two native items.</summary>
            void Compare(IShellItem other, uint hint, out int order);
        }
#else
        /// <summary>Reports the Windows-only browsing boundary without changing the queue.</summary>
        /// <param name="initialDirectory">The requested starting directory.</param>
        /// <returns>No result on an unsupported host.</returns>
        internal static string[] Open(string initialDirectory) => throw new PlatformNotSupportedException("Multi-file browsing requires the Windows Editor. Drag Markdown files into the queue instead.");
#endif
    }
}

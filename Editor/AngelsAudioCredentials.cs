// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Geurts.GameForge.Angels.Editor
{
    /// <summary>Stores the Windows audio credential outside Unity, its project files and the Codex process.</summary>
    internal static class AngelsAudioCredentials
    {
        private const string Target = "GeurtsGameForge/Angels/OpenAiAudio";
        internal static string TargetForTests;
        private static string CurrentTarget => TargetForTests ?? Target;
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct Credential
        {
            internal uint Flags, Type;
            internal string TargetName, Comment;
            internal System.Runtime.InteropServices.ComTypes.FILETIME LastWritten;
            internal uint CredentialBlobSize;
            internal IntPtr CredentialBlob;
            internal uint Persist, AttributeCount;
            internal IntPtr Attributes;
            internal string TargetAlias, UserName;
        }
        /// <summary>Obtains a Windows-owned native credential buffer for the named generic target.</summary>
        /// <param name="target">The Windows Credential Manager target name.</param>
        /// <param name="type">The native credential type.</param>
        /// <param name="flags">The reserved Windows flags.</param>
        /// <param name="credential">The native pointer released with CredFree on success.</param>
        /// <returns>Whether Windows returned the credential.</returns>
        [DllImport("advapi32.dll", EntryPoint = "CredReadW", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool Read(string target, uint type, uint flags, out IntPtr credential);
        /// <summary>Writes the supplied generic credential to Windows secure storage.</summary>
        /// <param name="credential">The native-layout credential and temporary blob pointer.</param>
        /// <param name="flags">The reserved Windows flags.</param>
        /// <returns>Whether Windows persisted the credential.</returns>
        [DllImport("advapi32.dll", EntryPoint = "CredWriteW", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool Write(ref Credential credential, uint flags);
        /// <summary>Removes the given credential target from Windows secure storage.</summary>
        /// <param name="target">The target name owned by audio analysis.</param>
        /// <param name="type">The native credential type.</param>
        /// <param name="flags">The reserved Windows flags.</param>
        /// <returns>Whether Windows found and removed the target.</returns>
        [DllImport("advapi32.dll", EntryPoint = "CredDeleteW", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool Delete(string target, uint type, uint flags);
        /// <summary>Releases a Windows-owned credential buffer after inspection.</summary>
        /// <param name="credential">The native pointer obtained from a successful read.</param>
        [DllImport("advapi32.dll")] private static extern void CredFree(IntPtr credential);

        /// <summary>Reads credential identity without copying the stored secret blob.</summary>
        /// <returns>The current non-secret identity, or an empty string if absent.</returns>
        internal static string Identity()
        {
            RequireWindows();
            if (!Read(CurrentTarget, 1, 0, out var pointer))
            {
                if (Marshal.GetLastWin32Error() == 1168) return "";
                throw new IOException("Windows credential storage is unavailable. Check your Windows user session.");
            }
            try { return IdentityOf(Marshal.PtrToStructure<Credential>(pointer)); }
            finally { CredFree(pointer); }
        }
        /// <summary>Saves a validated key under a new identity and clears the temporary byte buffers.</summary>
        /// <param name="key">The explicitly supplied API key.</param>
        /// <returns>The non-secret identity of the saved credential.</returns>
        internal static string Save(string key)
        {
            RequireWindows();
            if (string.IsNullOrEmpty(key) || key.Length > 512 || !key.StartsWith("sk-", StringComparison.Ordinal) ||
                Array.Exists(key.ToCharArray(), c => c <= 32 || c > 126))
                throw new ArgumentException("Enter an OpenAI API key without spaces. It is stored in Windows Credential Manager.");
            var bytes = Encoding.UTF8.GetBytes(key);
            var pointer = Marshal.AllocHGlobal(bytes.Length);
            try
            {
                Marshal.Copy(bytes, 0, pointer, bytes.Length);
                var credential = new Credential { Type = 1, TargetName = CurrentTarget, UserName = Guid.NewGuid().ToString("N"),
                    Persist = 2, CredentialBlob = pointer, CredentialBlobSize = (uint)bytes.Length };
                if (!Write(ref credential, 0)) throw new IOException("Windows could not save the API key securely.");
                return Identity();
            }
            finally { for (int i = 0; i < bytes.Length; i++) Marshal.WriteByte(pointer, i, 0); Marshal.FreeHGlobal(pointer); Array.Clear(bytes, 0, bytes.Length); }
        }
        /// <summary>Deletes only the owned audio-credential target, tolerating an already absent key.</summary>
        internal static void Forget()
        {
            RequireWindows();
            if (!Delete(CurrentTarget, 1, 0) && Marshal.GetLastWin32Error() != 1168) throw new IOException("Windows could not remove the saved API key.");
        }
        /// <summary>Reads the key for authentication only when its reviewed identity is still current.</summary>
        /// <param name="identity">The non-secret identity approved for the operation.</param>
        /// <returns>The secret used by the request authentication header.</returns>
        internal static string Secret(string identity)
        {
            RequireWindows();
            if (string.IsNullOrEmpty(identity) || !Read(CurrentTarget, 1, 0, out var pointer)) throw new IOException("Save an OpenAI audio API key and review audio analysis again.");
            try
            {
                var credential = Marshal.PtrToStructure<Credential>(pointer);
                if (IdentityOf(credential) != identity || credential.CredentialBlobSize == 0 || credential.CredentialBlobSize > 512)
                    throw new IOException("The saved audio API key changed. Review audio analysis again.");
                var bytes = new byte[(int)credential.CredentialBlobSize];
                try { Marshal.Copy(credential.CredentialBlob, bytes, 0, bytes.Length); return Encoding.UTF8.GetString(bytes); }
                finally { Array.Clear(bytes, 0, bytes.Length); }
            }
            finally { CredFree(pointer); }
        }
        /// <summary>Rejects platforms without the supported Windows credential store.</summary>
        private static void RequireWindows()
        { if (Environment.OSVersion.Platform != PlatformID.Win32NT) throw new InvalidOperationException("OpenAI audio analysis requires the Windows Editor and Windows Credential Manager."); }
        /// <summary>Combines the credential's non-secret generation marker and Windows write time.</summary>
        /// <param name="credential">The native credential returned by Windows.</param>
        /// <returns>The identity used to detect replacement.</returns>
        private static string IdentityOf(Credential credential)
        {
            if (!Guid.TryParseExact(credential.UserName, "N", out _)) throw new IOException("The stored audio credential needs fresh secure setup.");
            ulong written = ((ulong)(uint)credential.LastWritten.dwHighDateTime << 32) | (uint)credential.LastWritten.dwLowDateTime;
            return credential.UserName + "_" + written.ToString("X16");
        }
    }
}

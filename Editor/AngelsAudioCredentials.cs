// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Geurts.GameForge.Angels.Editor
{
    // Secrets never enter Unity serialization, project files, CLI arguments, logs or environment variables.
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
        [DllImport("advapi32.dll", EntryPoint = "CredReadW", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool Read(string target, uint type, uint flags, out IntPtr credential);
        [DllImport("advapi32.dll", EntryPoint = "CredWriteW", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool Write(ref Credential credential, uint flags);
        [DllImport("advapi32.dll", EntryPoint = "CredDeleteW", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool Delete(string target, uint type, uint flags);
        [DllImport("advapi32.dll")] private static extern void CredFree(IntPtr credential);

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
        internal static void Forget()
        {
            RequireWindows();
            if (!Delete(CurrentTarget, 1, 0) && Marshal.GetLastWin32Error() != 1168) throw new IOException("Windows could not remove the saved API key.");
        }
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
        private static void RequireWindows()
        { if (Environment.OSVersion.Platform != PlatformID.Win32NT) throw new InvalidOperationException("OpenAI audio analysis requires the Windows Editor and Windows Credential Manager."); }
        private static string IdentityOf(Credential credential)
        {
            if (!Guid.TryParseExact(credential.UserName, "N", out _)) throw new IOException("The stored audio credential needs fresh secure setup.");
            ulong written = ((ulong)(uint)credential.LastWritten.dwHighDateTime << 32) | (uint)credential.LastWritten.dwLowDateTime;
            return credential.UserName + "_" + written.ToString("X16");
        }
    }
}

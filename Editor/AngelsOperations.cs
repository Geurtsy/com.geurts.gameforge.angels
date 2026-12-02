// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using UnityEditor;
using UnityEngine;

namespace Geurts.GameForge.Angels.Editor
{
    /// <summary>Single owner gate and retained outcome shared by explicit Angels operations and the reviewed saved import policy.</summary>
    public static class AngelsOperations
    {
        public const string PackageId = "com.geurts.gameforge.angels";
        public static string ProjectRoot => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        public static bool Busy { get; private set; }
        public static string LastResult { get; private set; } = "Select a tool and review its target before applying changes.";
        public static bool Failed { get; private set; }
        public static event Action Changed;
        public static string UnavailableReason => Busy ? "Angels is working. Wait for this operation to finish." :
            BrickHost.Current?.Find(PackageId)?.Status != BRICK_STATUS.RUNNING ? "Enable Angels in God before using project tools." : ForgeEditorOperations.UnavailableReason;
        /// <summary>Validates the current owner, Editor and local content before beginning an explicit operation.</summary>
        public static void RequireAvailable()
        {
            string reason = UnavailableReason;
            if (reason != null) throw new InvalidOperationException(reason);
            var foundation = CommandmentsIntegration.InspectLocalFoundation();
            if (!foundation.Ready) throw new InvalidOperationException(foundation.Reason);
        }
        /// <summary>Rejects mutation outside the open Unity project.</summary>
        /// <param name="root">Project root selected for the pending operation.</param>
        internal static void RequireProjectRoot(string root)
        {
            if (!string.Equals(Path.GetFullPath(root).TrimEnd('\\', '/'), ProjectRoot.TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Angels mutations target the active Unity project root. Open the selected project in Unity before applying its tools.");
        }
        /// <summary>Notifies all observers and retains a listener failure in the owner status.</summary>
        private static void Notify()
        {
            foreach (Action callback in Changed?.GetInvocationList() ?? Array.Empty<Delegate>())
                try { callback(); } catch (Exception error) { Failed = true; LastResult = "Angels status listener failed: " + error.Message; }
        }
        /// <summary>Runs a synchronous owner action within the shared busy guard.</summary>
        /// <typeparam name="T">Operation result type.</typeparam>
        /// <param name="action">Validated explicit operation to execute.</param>
        /// <returns>The underlying operation result.</returns>
        internal static T Run<T>(Func<T> action)
        {
            RequireAvailable(); Busy = true; Failed = false; Notify();
            try { T result = action(); LastResult = result?.ToString() ?? "Operation cancelled."; return result; }
            catch (Exception error) { Failed = true; LastResult = error.Message; throw; }
            finally { Busy = false; Notify(); }
        }
        /// <summary>Keeps the owner busy until an asynchronous action returns or fails.</summary>
        /// <typeparam name="T">Operation result type.</typeparam>
        /// <param name="action">Validated explicit operation to await.</param>
        /// <returns>The awaited operation result.</returns>
        internal static async System.Threading.Tasks.Task<T> RunAsync<T>(Func<System.Threading.Tasks.Task<T>> action)
        {
            RequireAvailable(); Busy = true; Failed = false; Notify();
            try { T result = await action(); LastResult = result?.ToString() ?? "Operation cancelled."; return result; }
            catch (Exception error) { Failed = true; LastResult = error.Message; throw; }
            finally { Busy = false; Notify(); }
        }
    }

    /// <summary>Editor-only lifecycle entry for deliberate owner actions and explicitly enabled automatic new imports.</summary>
    [Brick]
    public sealed class AngelsBrick : IBrick, IBrickSettingsValidation
    {
        /// <summary>Checks supported saved configuration while disabled or running, without starting services or repairing stored values.</summary>
        /// <param name="json">The complete object payload from this owner's settings envelope.</param>
        public void ValidateSettingsJson(string json) => BrickSettingsStore.ValidateJson<AngelsAutoSortSettings>(json);

        public string Id => AngelsOperations.PackageId;
        public string DisplayName => "Geurts Game Forge Angels";
        public string Version => "0.12.12";
        public string[] Dependencies => new[] { BrickHost.GodId };
        /// <summary>Acquires the operation guard and resumes saved import history without scanning or running installers.</summary>
        /// <param name="context">The God-owned lifetime that releases the operation guard and import scheduler.</param>
        public void Start(BrickContext context)
        {
            context.Own(CommandmentsIntegration.RegisterOperationGuard(() => AngelsOperations.Busy ? "Wait for Angels project tools to finish." : null));
            context.Own(AngelsAutoSort.Attach(context.Settings));
        }
        /// <summary>The God context releases its operation guard and import scheduler. Existing project artifacts are retained.</summary>
        public void Stop() => AngelsAutoSort.OwnerStopping();
    }
}

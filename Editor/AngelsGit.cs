// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Geurts.GameForge.God.Editor;

namespace Geurts.GameForge.Angels.Editor
{
    /// <summary>Bounded local Git inspection and explicit initialization. Never configures remotes, stages, commits or pushes.</summary>
    public static class AngelsGit
    {
        /// <summary>Captures local Git executable and repository ownership observations for explicit Angels project maintenance.</summary>
        public sealed class Inspection
        {
            public bool ExecutableAvailable { get; internal set; }
            public bool CanInitialize { get; internal set; }
            public string Root { get; internal set; }
            public string Detail { get; internal set; }
            /// <summary>Returns the already captured Git inspection detail without starting another process.</summary>
            /// <returns>The string result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
            public override string ToString() => Detail;
        }
        /// <summary>Retains the exit code and bounded output from a single local Git process.</summary>
        private sealed class Result { internal int ExitCode; internal string Output, Error; }
        /// <summary>Inspects the explicitly selected project root and enclosing repository without writes.</summary>
        /// <param name="projectRoot">Caller-supplied string input selecting the project root for this operation.</param>
        /// <param name="cancellation">Caller-owned cancellation token; already completed changes retain their documented ownership.</param>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        public static async Task<Inspection> InspectAsync(string projectRoot, CancellationToken cancellation = default)
        {
            string root = ValidateRoot(projectRoot);
            Result version;
            try { version = await Execute(root, cancellation, "--version").ConfigureAwait(false); }
            catch (System.ComponentModel.Win32Exception) { return new Inspection { Root = root, Detail = "Git executable unavailable. Install Git through your chosen official distribution, then inspect again." }; }
            if (version.ExitCode != 0) return new Inspection { Root = root, Detail = "Git could not report its version: " + version.Error };
            for (string ancestor = root; !string.IsNullOrEmpty(ancestor); ancestor = Path.GetDirectoryName(ancestor))
            {
                string metadata = Path.Combine(ancestor, ".git");
                ForgeProjectPaths.SafePath(ancestor, ".git");
                if (!File.Exists(metadata) && !Directory.Exists(metadata)) continue;
                var bare = await Execute(root, cancellation, "rev-parse", "--is-bare-repository").ConfigureAwait(false);
                var top = await Execute(root, cancellation, "rev-parse", "--show-toplevel").ConfigureAwait(false);
                if (bare.ExitCode != 0 || top.ExitCode != 0 || bare.Output.Trim() == "true")
                    return new Inspection { Root = root, ExecutableAvailable = true, Detail = "Existing bare, inaccessible or invalid Git metadata was preserved: " + metadata + ". " + bare.Error + top.Error };
                var gitDir = await Execute(root, cancellation, "rev-parse", "--absolute-git-dir").ConfigureAwait(false);
                var super = await Execute(root, cancellation, "rev-parse", "--show-superproject-working-tree").ConfigureAwait(false);
                string owner = Path.GetFullPath(top.Output.Trim()).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                string kind = super.Output.Trim().Length > 0 ? "Submodule" : File.Exists(metadata) ? "Linked worktree or separate Git directory" : "Repository";
                return new Inspection { Root = root, ExecutableAvailable = true, Detail = kind + " already governs this project. Working-tree root: " + owner + ". Git directory: " + gitDir.Output.Trim() +
                    (SameWorkingTree(owner, root) ? ". No initialization is needed." : ". The parent repository is preserved; Angels will not create a nested repository.") };
            }
            var probe = await Execute(root, cancellation, "rev-parse", "--is-inside-work-tree").ConfigureAwait(false);
            if (probe.ExitCode == 0) return new Inspection { Root = root, ExecutableAvailable = true, Detail = "Git reports an enclosing or bare repository. Review its metadata; initialization is blocked." };
            if (probe.ExitCode != 128 || !probe.Error.Contains("not a git repository"))
                return new Inspection { Root = root, ExecutableAvailable = true, Detail = "Git could not classify the selected root safely; initialization is blocked. " + probe.Error };
            // A bare repository without .git is also metadata, never a fresh Unity project.
            if (File.Exists(Path.Combine(root, "HEAD")) && Directory.Exists(Path.Combine(root, "objects")))
                return new Inspection { Root = root, ExecutableAvailable = true, Detail = "Possible bare Git metadata exists at the project root. It was preserved; initialization is blocked." };
            return new Inspection { Root = root, ExecutableAvailable = true, CanInitialize = true, Detail = "Git is available. No enclosing repository or conflicting metadata found. Local initialization may create only " + Path.Combine(root, ".git") + "." };
        }
        /// <summary>Confirms the exact root and branch through the owning UI, then initializes local metadata and verifies ownership.</summary>
        /// <param name="projectRoot">Caller-supplied string input selecting the project root for this operation.</param>
        /// <param name="initialBranch">Caller-supplied string input selecting the initial branch for this operation.</param>
        /// <param name="cancellation">Caller-owned cancellation token; already completed changes retain their documented ownership.</param>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        public static async Task<string> InitializeAsync(string projectRoot, string initialBranch = "main", CancellationToken cancellation = default)
        { return (await InitializeWithOutcomeAsync(projectRoot, initialBranch, cancellation)).Detail; }
        /// <summary>Distinguishes a declined local Git review from a verified initialization.</summary>
        private sealed class InitializationOutcome { public string Detail; public bool Cancelled; }
        /// <summary>Classifies the active project, reviews its exact metadata target and initializes only after acceptance.</summary>
        /// <param name="projectRoot">The active Unity project root.</param>
        /// <param name="initialBranch">The requested initial Git branch.</param>
        /// <param name="cancellation">Cancels the owned process steps.</param>
        /// <returns>The reviewed operation outcome.</returns>
        private static async Task<InitializationOutcome> InitializeWithOutcomeAsync(string projectRoot, string initialBranch, CancellationToken cancellation)
{
            AngelsOperations.RequireProjectRoot(projectRoot);
            AngelsOperations.RequireAvailable();
            var before = await InspectAsync(projectRoot, cancellation);
            if (!before.CanInitialize) throw new InvalidOperationException(before.Detail);
            if (!Regex.IsMatch(initialBranch ?? "", "^[A-Za-z0-9][A-Za-z0-9._/-]*$") || initialBranch.Contains("..") || initialBranch.EndsWith(".", StringComparison.Ordinal) ||
                initialBranch.EndsWith("/", StringComparison.Ordinal) || initialBranch.Contains("//") || initialBranch.EndsWith(".lock", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Choose a valid initial Git branch name.");
            if (!AngelsConfirmation.Confirm("Initialize local Git", "Create local Git metadata at:\n" + Path.Combine(before.Root, ".git") + "\nInitial branch: " + initialBranch +
                "\n\nThis does not stage files, commit, configure a remote, push or alter global Git settings. Configured templates and Git redirect variables are disabled for this operation."))
                return new InitializationOutcome { Detail = "Git initialization cancelled; no changes made.", Cancelled = true };
            return new InitializationOutcome { Detail = await AngelsOperations.RunAsync(() => InitializeReviewedAsync(before.Root, initialBranch, cancellation)) };
        }
        /// <summary>Returns the same reviewed Git action with an explicit cancelled/completed outcome and verified metadata target.</summary>
        /// <param name="request">Explicit selected inputs and arguments for this operation; no implicit project-wide scope is added.</param>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        public static async Task<ForgeOperationResult> InitializeOperationAsync(ForgeOperationRequest request)
        {
            string root = AngelsOperations.ProjectRoot;
            var result = await InitializeWithOutcomeAsync(root, request.Argument("initial_branch", "main"), default);
            return new ForgeOperationResult(AngelsOperations.PackageId, request.OperationId, result.Cancelled ? FORGE_OPERATION_STATUS.CANCELLED : FORGE_OPERATION_STATUS.SUCCEEDED,
                result.Detail, new[] { ForgeTarget.File(Path.Combine(root, ".git")) }, result.Cancelled ? FORGE_VERIFICATION.NOT_APPLICABLE : FORGE_VERIFICATION.VERIFIED);
        }

        /// <summary>Rechecks repository ownership, creates local metadata and verifies the exact resulting worktree and branch.</summary>
        /// <param name="projectRoot">The previously reviewed Unity root.</param>
        /// <param name="initialBranch">The branch validated by Git.</param>
        /// <param name="cancellation">Cancels the bounded local operation.</param>
        /// <returns>The verified initialization detail.</returns>
        internal static async Task<string> InitializeReviewedAsync(string projectRoot, string initialBranch, CancellationToken cancellation = default)
        {
            string root = ValidateRoot(projectRoot);
                var current = await InspectAsync(root, cancellation).ConfigureAwait(false);
                if (!current.CanInitialize) throw new InvalidOperationException("Repository state changed before initialization. " + current.Detail);
                var branch = await Execute(root, cancellation, "check-ref-format", "--branch", initialBranch).ConfigureAwait(false);
                if (branch.ExitCode != 0) throw new ArgumentException("Git rejected the initial branch: " + branch.Error);
                var result = await Execute(root, cancellation, "init", "--template=", "--initial-branch=" + initialBranch, "--", root).ConfigureAwait(false);
                if (result.ExitCode != 0) throw new IOException("Git initialization failed; review any created metadata at " + Path.Combine(root, ".git") + ". " + result.Error);
                var top = await Execute(root, cancellation, "rev-parse", "--show-toplevel").ConfigureAwait(false);
                var head = await Execute(root, cancellation, "symbolic-ref", "--short", "HEAD").ConfigureAwait(false);
                if (top.ExitCode != 0 || head.ExitCode != 0 || !SameWorkingTree(top.Output.Trim(), root) || head.Output.Trim() != initialBranch)
                    throw new IOException("Git created metadata but exact working-tree/branch verification failed. Inspect " + root + " before retrying.");
                return "Local repository initialized at " + root + " on " + initialBranch + ". No files were staged or committed.";
        }
        /// <summary>Requires an absolute regular root containing the three expected Unity directories.</summary>
        /// <param name="root">The explicit project directory.</param>
        /// <returns>The normalized Unity project root.</returns>
        internal static string ValidateRoot(string root)
        {
            if (string.IsNullOrWhiteSpace(root) || !Path.IsPathRooted(root)) throw new ArgumentException("Choose an absolute existing Unity project root.");
            root = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            foreach (string folder in new[] { "Assets", "Packages", "ProjectSettings" })
                if (!Directory.Exists(ForgeProjectPaths.SafePath(root, folder))) throw new DirectoryNotFoundException("Missing Unity root folder: " + folder);
            return root;
        }
        /// <summary>Compares worktree roots, expanding an existing Windows short alias when needed.</summary>
        /// <param name="observed">The root reported by Git.</param>
        /// <param name="selected">The already validated project root.</param>
        /// <returns>Whether both paths identify the same normalized worktree.</returns>
        private static bool SameWorkingTree(string observed, string selected)
        {
            string reportedRoot = Path.GetFullPath(observed).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (string.Equals(reportedRoot, selected, StringComparison.OrdinalIgnoreCase)) return true;
            if (Environment.OSVersion.Platform != PlatformID.Win32NT) return false;

            // Git for Windows can expand an 8.3 alias even when Unity retains it.
            // Expand names only. All project containment and reparse checks still apply.
            string expanded = ExpandWindowsPath(selected);
            return expanded != null && string.Equals(ExpandWindowsPath(reportedRoot), expanded, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Resolves the existing path's long Windows spelling within the supported path limit.</summary>
        /// <param name="path">An absolute existing path.</param>
        /// <returns>The long spelling, or null if it could not be resolved within the limit.</returns>
        private static string ExpandWindowsPath(string path)
        {
            var buffer = new StringBuilder(260);
            uint count = GetLongPathName(path, buffer, (uint)buffer.Capacity);
            return count > 0 && count < buffer.Capacity ? buffer.ToString() : null;
        }

        /// <summary>Asks Windows to expand existing 8.3 components without following a worktree redirect.</summary>
        /// <param name="shortPath">The absolute path that may contain aliases.</param>
        /// <param name="longPath">The buffer receiving its long spelling.</param>
        /// <param name="bufferLength">Capacity including the terminating null character.</param>
        /// <returns>The written length, required buffer length, or zero on failure.</returns>
        [DllImport("kernel32.dll", EntryPoint = "GetLongPathNameW", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern uint GetLongPathName(string shortPath, StringBuilder longPath, uint bufferLength);

        /// <summary>Runs one bounded noninteractive local Git command with redirect variables and external configuration removed.</summary>
        /// <param name="root">The verified working directory.</param>
        /// <param name="cancellation">Cancels local inspection or initialization.</param>
        /// <param name="arguments">The separate Git arguments to quote.</param>
        /// <returns>The exit code and captured bounded streams.</returns>
        private static async Task<Result> Execute(string root, CancellationToken cancellation, params string[] arguments)
        {
            var start = new ProcessStartInfo("git") { WorkingDirectory = root, UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
                Arguments = string.Join(" ", arguments.Select(Quote)) };
            foreach (string key in start.EnvironmentVariables.Keys.Cast<string>().Where(key => key.StartsWith("GIT_", StringComparison.OrdinalIgnoreCase)).ToArray()) start.EnvironmentVariables.Remove(key);
            start.EnvironmentVariables["LC_ALL"] = "C"; start.EnvironmentVariables["LANG"] = "C";
            start.EnvironmentVariables["GIT_TERMINAL_PROMPT"] = "0"; start.EnvironmentVariables["GCM_INTERACTIVE"] = "Never";
            start.EnvironmentVariables["GIT_OPTIONAL_LOCKS"] = "0"; start.EnvironmentVariables["GIT_CONFIG_NOSYSTEM"] = "1";
            // A regular empty config works with Git for Windows without consulting user configuration.
            string emptyConfig = Path.GetTempFileName();
            start.EnvironmentVariables["GIT_CONFIG_GLOBAL"] = emptyConfig;
            try
            {
                using (var process = new Process { StartInfo = start })
                using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation))
                {
                    bool started = false;
                    timeout.CancelAfter(TimeSpan.FromSeconds(15));
                    try
                    {
                        started = process.Start();
                        if (!started) throw new IOException("Git process could not start.");
                        var output = ReadBounded(process.StandardOutput); var error = ReadBounded(process.StandardError);
                        while (!process.HasExited) { if (output.IsFaulted) await output.ConfigureAwait(false); if (error.IsFaulted) await error.ConfigureAwait(false); await Task.Delay(25, timeout.Token).ConfigureAwait(false); }
                        return new Result { ExitCode = process.ExitCode, Output = await output.ConfigureAwait(false), Error = await error.ConfigureAwait(false) };
                    }
                    catch (OperationCanceledException) { throw new IOException("Local Git inspection/initialization timed out or was cancelled. Review the displayed root before retrying."); }
                    finally { if (started && !process.HasExited) process.Kill(); }
                }
            }
            finally { File.Delete(emptyConfig); }
        }
        /// <summary>Reads one process output stream without accepting unbounded text.</summary>
        /// <param name="reader">The owned stdout or stderr reader.</param>
        /// <returns>The complete accepted text.</returns>
        private static async Task<string> ReadBounded(StreamReader reader)
        {
            var text = new StringBuilder(); var buffer = new char[4096]; int count;
            while ((count = await reader.ReadAsync(buffer, 0, buffer.Length).ConfigureAwait(false)) != 0)
            { if (text.Length + count > 65536) throw new IOException("Git output exceeded the 64 KiB bound."); text.Append(buffer, 0, count); }
            return text.ToString();
        }
        /// <summary>Quotes a single Windows process argument while retaining embedded quotes and trailing backslashes.</summary>
        /// <param name="value">The unquoted argument.</param>
        /// <returns>Its quoted process argument.</returns>
        internal static string Quote(string value) => "\"" + Regex.Replace(value, "(\\\\*)\"", "$1$1\\\"").TrimEnd('\\') +
            new string('\\', (value.Length - value.TrimEnd('\\').Length) * 2) + "\"";
    }
}

// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.

using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

using Geurts.GameForge.God.Editor;

namespace Geurts.GameForge.Angels.Editor
{
    /// <summary>Creates a missing project-root Git ignore file after confirmation and preserves existing files.</summary>
    internal static class GitIgnoreInstaller
    {
        internal const string ActionLabel = "Install Geurts .gitignore";
        /// <summary>Runs the explicit installation action and reports the result through the Angels Editor.</summary>
        internal static void ConfirmAndInstall()
        {
            if (!CanInstall())
            {
                return;
            }

            try
            {
                string projectRoot = AngelsOperations.ProjectRoot;
                if (!InstallWithConfirmation(projectRoot, GitIgnoreInstallConfirmation.Confirm))
                {
                    if (File.Exists(Path.Combine(projectRoot, ".gitignore")))
                        EditorUtility.DisplayDialog("Geurts .gitignore Preserved",
                            "Your existing .gitignore has different rules and was preserved. Review it before continuing project setup.", "Close");
                    return;
                }

                string message = "Installed the GeurtsGameForgeCommandments template at:\n" +
                                 Path.Combine(projectRoot, ".gitignore");
                EditorUtility.DisplayDialog("Geurts .gitignore Installed", message, "Close");
            }
            catch (Exception exception)
            {
                EditorUtility.DisplayDialog("Geurts .gitignore Installation Failed", exception.Message, "Close");
            }
        }

        /// <summary>Checks whether the existing Angels operation guard allows setup work.</summary>
        /// <returns>True when setup is available.</returns>
        private static bool CanInstall()
        {
            return AngelsOperations.UnavailableReason == null;
        }

        /// <summary>Verifies an existing file or creates the approved payload after confirmation and path revalidation.</summary>
        /// <param name="projectRoot">Explicit Unity project root.</param>
        /// <param name="confirm">Callback that reviews the exact destination.</param>
        /// <returns>True for equivalent existing text or verified creation.</returns>
        internal static bool InstallWithConfirmation(string projectRoot, Func<string, bool> confirm)
        {
            string fullRoot = Path.GetFullPath(projectRoot);
            string target = Path.Combine(fullRoot, ".gitignore");
            ValidateDestination(fullRoot);
            if (File.Exists(target))
                return GitIgnoreTemplateReader.MatchesApprovedPayload(File.ReadAllBytes(target), GitIgnoreTemplateReader.Load(fullRoot));
            string message = "This installs the .gitignore template from GeurtsGameForgeCommandments at:\n\n" +
                             target + "\n\n" +
                             "The file is created only when missing. Existing ignore rules are preserved unchanged. " +
                             "Git tracking state will not be changed.";
            if (!confirm(message))
            {
                return false;
            }

            // Load and validate the documentation-owned payload before touching the destination.
            byte[] payload = GitIgnoreTemplateReader.Load(fullRoot);
            ValidateDestination(fullRoot);

            // CreateNew preserves a file introduced after the confirmation, including hard links.
            using (FileStream stream = new FileStream(target, FileMode.CreateNew, FileAccess.Write))
            {
                stream.Write(payload, 0, payload.Length);
            }

            if (!File.ReadAllBytes(target).SequenceEqual(payload))
            {
                throw new IOException("The installed .gitignore could not be verified. Run the installer again.");
            }

            return true;
        }

        /// <summary>Rejects unsafe ancestors or an invalid project-root Git ignore target before access.</summary>
        /// <param name="projectRoot">Explicit Unity project root.</param>
        internal static void ValidateDestination(string projectRoot)
        {
            string target = Path.GetFullPath(Path.Combine(projectRoot, ".gitignore"));
            string volume = Path.GetPathRoot(target);
            // Validate every ancestor, including the project root, before inspecting or creating the file.
            ForgeProjectPaths.RequireRegularTarget(volume,
                target.Substring(volume.Length).Replace('\\', '/'), false);
        }
    }
}

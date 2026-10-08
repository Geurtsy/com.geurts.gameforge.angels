// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Geurts.GameForge.God.Editor;
using UnityEditor;
using UnityEngine;

namespace Geurts.GameForge.Angels.Editor
{
    /// <summary>Explicit semantic purpose for imported images; importer settings distinguish sprites only after that review.</summary>
    public enum ANGELS_IMAGE_PURPOSE { SKIP, TEXTURE_OR_SPRITE, ARTWORK_OR_REFERENCE }
    /// <summary>Explicit recording kind, required because an AudioClip alone cannot establish its naming prefix.</summary>
    public enum ANGELS_AUDIO_PURPOSE { SKIP, SOUND_EFFECT, MUSIC, VOICE, AMBIENCE }

    /// <summary>Reviewed category and semantic choices for future imports. Empty/ambiguous choices never fabricate names.</summary>
    [Serializable]
    public sealed class AngelsRenameRules
    {
        [Tooltip("Existing project category spelling in CapitalCamelCase, for example Environment or UserInterface.")] public string Category = "";
        [Tooltip("Choose whether images in this scope are textures/sprites, source artwork/reference, or excluded.")] public ANGELS_IMAGE_PURPOSE Images;
        [Tooltip("Choose the recording purpose for this scope, or exclude ambiguous audio.")] public ANGELS_AUDIO_PURPOSE Audio;
        internal AngelsRenameRules Copy() => new AngelsRenameRules { Category = Category, Images = Images, Audio = Audio };
        internal string Identity => Category + "|" + (int)Images + "|" + (int)Audio;
        internal void Validate()
        {
            if (Category == null || !Regex.IsMatch(Category, @"^[A-Z][A-Za-z0-9]*$") || Placeholder(Category))
                throw new InvalidOperationException("Choose an established, concrete CapitalCamelCase category, such as Environment or UserInterface.");
            if (!Enum.IsDefined(typeof(ANGELS_IMAGE_PURPOSE), Images) || !Enum.IsDefined(typeof(ANGELS_AUDIO_PURPOSE), Audio))
                throw new InvalidOperationException("Choose a supported image/audio purpose.");
        }
        internal static bool Placeholder(string value) => Regex.IsMatch(value, @"^(?:New|Final(?:V[0-9]+)?|Stuff|Test|Untitled)(?:[0-9]+)?$", RegexOptions.IgnoreCase);
    }

    /// <summary>Saved renaming configuration and actual shared import-pipeline state. Inspection never scans project assets.</summary>
    public sealed class AngelsAutoRenameStatus
    {
        public bool Enabled { get; internal set; }
        public bool Active { get; internal set; }
        public bool Paused { get; internal set; }
        public string SourceFolder { get; internal set; }
        public bool IncludeSubfolders { get; internal set; }
        public AngelsRenameRules Rules { get; internal set; }
        public int Pending { get; internal set; }
        public string Detail { get; internal set; }
        public string[] RecentResults { get; internal set; }
    }

    /// <summary>Opt-in naming of future first-party imports, coordinated with auto-sort in one deferred GUID-owned pipeline.</summary>
    /// <remarks>Help: choose the shared source scope, category and semantic purposes in Angels > Asset organization.
    /// Review name/path lookups, then enable. Existing assets, compliant names, prefabs and unsupported/ambiguous types stay unchanged.</remarks>
    public static class AngelsAutoRename
    {
        /// <summary>Returns detached saved settings and current outcomes without discovering, importing or renaming assets.</summary>
        /// <returns>Renaming settings and pipeline status.</returns>
        public static AngelsAutoRenameStatus Inspect()
        {
            var state = AngelsAutoSort.InspectPipeline(); var settings = state.Settings;
            return new AngelsAutoRenameStatus { Enabled = settings.RenameEnabled, Active = settings.RenameEnabled && state.Active,
                Paused = settings.RenameEnabled && state.Paused, SourceFolder = settings.SourceFolder, IncludeSubfolders = settings.IncludeSubfolders,
                Rules = (settings.RenameRules ?? new AngelsRenameRules()).Copy(), Pending = state.Pending, RecentResults = state.RecentResults,
                Detail = settings.RenameEnabled ? state.Detail : "Automatic renaming is off. Existing asset names stay unchanged." };
        }
        /// <summary>Reviews future naming effects and records existing GUIDs; shares the chosen scope with sorting, if enabled.</summary>
        /// <param name="sourceFolder">Existing first-party import folder below Assets.</param>
        /// <param name="includeSubfolders">Whether ordinary descendants are included.</param>
        /// <param name="rules">Explicit category and semantic purpose choices, copied before review.</param>
        /// <param name="firstPartyConfirmed">Acknowledges first-party ownership of the chosen scope.</param>
        /// <param name="nameAndPathReferencesReviewed">Acknowledges review of string/name/path lookups and external contracts.</param>
        /// <returns>True after saving; false if the cancel-default owner review is declined.</returns>
        public static bool Enable(string sourceFolder, bool includeSubfolders, AngelsRenameRules rules, bool firstPartyConfirmed, bool nameAndPathReferencesReviewed) =>
            AngelsAutoSort.EnableRenaming(sourceFolder, includeSubfolders, rules, firstPartyConfirmed, nameAndPathReferencesReviewed);
        /// <summary>Disables naming and drops queued work; separately enabled sorting remains configured. Completed changes remain.</summary>
        public static void Disable() => AngelsAutoSort.DisableRenaming();
        /// <summary>Computes a supported proposed base filename without changing an asset. Throws for ambiguous/excluded names or kinds.</summary>
        /// <param name="path">Imported individual first-party asset path.</param>
        /// <param name="rules">Reviewed category and semantic purposes.</param>
        /// <returns>A compliant name, or the original compliant name, without extension.</returns>
        public static string PreviewName(string path, AngelsRenameRules rules) => AngelsAssetNames.Suggest(path, rules);
    }

    internal static class AngelsAssetNames
    {
        private static readonly Regex _structured = new Regex(@"^[A-Z][A-Z0-9]*_[A-Z][A-Za-z0-9]*_[A-Z][A-Za-z0-9]*$");
        internal static string GuidanceFingerprint() => AngelsAssetMoves.FingerprintWithNaming();
        internal static void RequireGuidance()
        {
            string text = CommandmentsIntegration.ReadLocalDocument("GeurtsTechniques/GeurtsForgeSetupTechnique.md");
            var match = Regex.Match(text, @"(?m)^\*\*Version:\*\* (?<value>\d+\.\d+\.\d+)\r?$");
            if (!match.Success || !Version.TryParse(match.Groups["value"].Value, out var version) || version < new Version(1, 2, 0))
                throw new InvalidOperationException("Update local Commandments to 0.49.0 or newer: automatic renaming requires Forge Setup technique 1.2.0.");
            string naming = CommandmentsIntegration.ReadLocalDocument("GeurtsTechniques/GeurtsNamingTechnique.md");
            if (!naming.Contains("TYPE_Category_Description")) throw new InvalidOperationException("Compatible local Naming guidance is required.");
        }
        internal static string Suggest(string path, AngelsRenameRules rules)
        {
            (rules ?? throw new ArgumentNullException(nameof(rules))).Validate();
            ForgeProjectPaths.SafePath(AngelsOperations.ProjectRoot, path);
            if (AngelsAssetMoves.ProtectedLocation(path) || !path.StartsWith("Assets/", StringComparison.Ordinal) || AssetDatabase.IsValidFolder(path))
                throw new InvalidOperationException("Vendor, generated, package and special-folder content is excluded from naming.");
            string prefix = Prefix(path, rules);
            string original = Path.GetFileNameWithoutExtension(path);
            if (_structured.IsMatch(original))
            {
                if (original.Split('_')[0] != prefix) throw new InvalidOperationException("The existing structured name conflicts with the reviewed asset kind; rename it through a separate authored review.");
                if (original.Split('_').Skip(1).Any(AngelsRenameRules.Placeholder)) throw new InvalidOperationException("The existing name contains a placeholder; choose a concrete authored identity.");
                return original; // Preserve existing category vocabulary and deliberate variant spelling.
            }
            if (Regex.IsMatch(original, @"^[A-Z][A-Z0-9]*_") || Regex.IsMatch(original, @"^(?:MAT|TEX|SPR|IMG|SND|MUS|VO|AMB|ANIM|ACTRL|AOVR)_", RegexOptions.IgnoreCase) ||
                original.Any(character => character > 127) || original.Contains("(") || original.Contains(")"))
                throw new InvalidOperationException("Legacy prefixes, non-ASCII identities and generated duplicate suffixes need a separately authored name.");
            var words = Regex.Split(original, @"[^A-Za-z0-9]+").Where(word => word.Length > 0).ToArray();
            if (words.Length == 0 || words.Any(AngelsRenameRules.Placeholder) || !char.IsLetter(words[0][0]))
                throw new InvalidOperationException("The filename does not establish a concrete description beginning with a letter.");
            string description = string.Concat(words.Select(word => char.ToUpperInvariant(word[0]) + word.Substring(1)));
            string proposed = prefix + "_" + rules.Category + "_" + description;
            if (!_structured.IsMatch(proposed)) throw new InvalidOperationException("The proposed name does not satisfy Commandments naming rules.");
            return proposed;
        }
        private static string Prefix(string path, AngelsRenameRules rules)
        {
            Type type = AssetDatabase.GetMainAssetTypeAtPath(path);
            if (type == typeof(Material)) return "MAT";
            if (type == typeof(Texture2D) || type == typeof(Sprite))
            {
                if (rules.Images == ANGELS_IMAGE_PURPOSE.ARTWORK_OR_REFERENCE) return "IMG";
                if (rules.Images == ANGELS_IMAGE_PURPOSE.TEXTURE_OR_SPRITE)
                    return AssetImporter.GetAtPath(path) is TextureImporter importer && importer.textureType == TextureImporterType.Sprite ? "SPR" : "TEX";
                throw new InvalidOperationException("Image purpose is ambiguous; choose textures/sprites or artwork/reference for this source scope.");
            }
            if (type == typeof(AudioClip))
            {
                switch (rules.Audio)
                {
                    case ANGELS_AUDIO_PURPOSE.SOUND_EFFECT: return "SND";
                    case ANGELS_AUDIO_PURPOSE.MUSIC: return "MUS";
                    case ANGELS_AUDIO_PURPOSE.VOICE: return "VO";
                    case ANGELS_AUDIO_PURPOSE.AMBIENCE: return "AMB";
                    default: throw new InvalidOperationException("Audio purpose is ambiguous; choose its recording kind for this source scope.");
                }
            }
            if (type == typeof(AnimationClip) && Path.GetExtension(path).Equals(".anim", StringComparison.OrdinalIgnoreCase)) return "ANIM";
            if (type == typeof(AnimatorOverrideController)) return "AOVR";
            if (type == typeof(UnityEditor.Animations.AnimatorController)) return "ACTRL";
            throw new InvalidOperationException("Prefabs require authored root/role correspondence. Scripts, scenes, sub-assets and other unsupported kinds are excluded from automatic renaming.");
        }
    }
}

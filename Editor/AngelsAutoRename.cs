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

    /// <summary>Reviewed naming source and optional hints for future imports and incoming moves. Empty/ambiguous choices never fabricate names.</summary>
    [Serializable]
    public sealed class AngelsRenameRules
    {
        [Tooltip("Existing project category spelling in CapitalCamelCase, for example Environment or UserInterface.")] public string Category = "";
        [Tooltip("Choose whether images in this scope are textures/sprites, source artwork/reference, or excluded.")] public ANGELS_IMAGE_PURPOSE Images;
        [Tooltip("Choose the recording purpose for this scope, or exclude ambiguous audio.")] public ANGELS_AUDIO_PURPOSE Audio;
        [Tooltip("Format the filename locally, or ask Codex for all three name segments using asset/project evidence.")] public ANGELS_NAMING_SOURCE Source;
        [Tooltip("Installed signed-in Windows Codex executable. Angels never copies its sign-in credentials.")] public string CodexExecutable = "";
        [Tooltip("Optional additional naming notes. Commandments and the primary game-design document are included automatically after review.")] public string CodexContext = "";
        [Tooltip("Analyse actual audio through the separately billed OpenAI audio API before Codex naming. Requires separate key setup and sharing review.")] public bool AnalyseAudio;
        [Tooltip("Non-secret identity of the reviewed Windows-stored audio API credential. Never an API key.")] public string AudioCredentialIdentity = "";
        /// <summary>Copies reviewed rules so later UI edits cannot change the pending operation.</summary>
        /// <returns>A detached copy of the reviewed rules.</returns>
        internal AngelsRenameRules Copy() => new AngelsRenameRules { Category = Category, Images = Images, Audio = Audio,
            Source = Source, CodexExecutable = CodexExecutable, CodexContext = CodexContext, AnalyseAudio = AnalyseAudio, AudioCredentialIdentity = AudioCredentialIdentity };
        internal string Identity => Category + "|unpadded_versions_v6|" + (int)Images + "|" + (int)Audio + (Source == ANGELS_NAMING_SOURCE.FILENAME ? "" :
            "|estimated_segments_v6_zero_based_versions|" + (int)Source + "|" + (CodexExecutable ?? "").Length + ":" + CodexExecutable + "|" + (CodexContext ?? "").Length + ":" + CodexContext +
            (AnalyseAudio ? "|audio:" + AngelsAudioAnalysis.Model + "|" + AngelsAudioAnalysis.SamplingPolicy + "|" + AudioCredentialIdentity : ""));
        /// <summary>Validates category, asset purposes and optional Codex prerequisites for this review.</summary>
        internal void Validate()
        {
            if (Source != ANGELS_NAMING_SOURCE.CODEX && (Category == null || !Regex.IsMatch(Category, @"^[A-Z][A-Za-z0-9]*$") || Placeholder(Category)))
                throw new InvalidOperationException("Choose an established, concrete CapitalCamelCase category, such as Environment or UserInterface.");
            if (!Enum.IsDefined(typeof(ANGELS_IMAGE_PURPOSE), Images) || !Enum.IsDefined(typeof(ANGELS_AUDIO_PURPOSE), Audio))
                throw new InvalidOperationException("Choose a supported image/audio purpose.");
            if (!Enum.IsDefined(typeof(ANGELS_NAMING_SOURCE), Source)) throw new InvalidOperationException("Choose filename naming or Codex visual naming.");
            if (Source == ANGELS_NAMING_SOURCE.CODEX)
            {
                if (AnalyseAudio) { AngelsAssetNames.RequireGuidance(true, true); AngelsAudioAnalysis.RequireCredential(AudioCredentialIdentity); }
                if ((Category ?? "").Length > 40) throw new InvalidOperationException("Choose a naming category of at most 40 characters for bounded Codex context.");
                try { AngelsCodexNaming.ValidateExecutable(CodexExecutable); }
                catch (Exception error) when (error is ArgumentException || error is IOException) { throw new InvalidOperationException(error.Message); }
                if (CodexContext != null && (CodexContext.Length > 2000 || CodexContext.Any(character => char.IsControl(character) && character != '\n' && character != '\r' && character != '\t')))
                    throw new InvalidOperationException("Additional naming context must contain at most 2000 readable characters; it may be left empty.");
            }
        }
        /// <summary>Identifies names reserved for generic production placeholders.</summary>
        /// <param name="value">Candidate name segment.</param>
        /// <returns>True when the segment denotes a placeholder.</returns>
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
    /// <remarks>Help: choose the shared source scope and Codex setup, or explicit filename category and purposes in Angels > Asset organization.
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

    /// <summary>Classifies first-party assets and validates or proposes their reviewed base filenames.</summary>
    internal static class AngelsAssetNames
    {
        private static readonly Regex _structured = new Regex(@"^[A-Z][A-Z0-9]*_[A-Z][A-Za-z0-9]*_[A-Z][A-Za-z0-9]*(?:_(?:0|[1-9][0-9]*))?$");
        // Legacy padding is recognized only as source evidence during a reviewed rename.
        private static readonly Regex _sourceStructured = new Regex(@"^[A-Z][A-Z0-9]*_[A-Z][A-Za-z0-9]*_[A-Z][A-Za-z0-9]*(?:_[0-9]+)?$");
        /// <summary>Computes the saved identity of the naming guidance used by asset moves.</summary>
        /// <returns>The guidance fingerprint.</returns>
        internal static string GuidanceFingerprint() => AngelsAssetMoves.FingerprintWithNaming();
        /// <summary>Requires installed Commandments guidance for the requested naming operation.</summary>
        /// <param name="codex">Whether Codex duplicate numbering is required.</param>
        /// <param name="audio">Whether source-audio analysis is required.</param>
        internal static void RequireGuidance(bool codex = false, bool audio = false)
        {
            string text = CommandmentsIntegration.ReadLocalDocument("GeurtsTechniques/GeurtsForgeSetupTechnique.md");
            var match = Regex.Match(text, @"(?m)^\*\*Version:\*\* (?<value>\d+\.\d+\.\d+)\r?$");
            if (!match.Success || !Version.TryParse(match.Groups["value"].Value, out var version) || version < new Version(1, 8, 2))
                throw new InvalidOperationException("Update local Commandments to 0.59.0 or newer: unpadded zero-based naming requires Forge Setup technique 1.8.2.");
            if (codex && version < new Version(1, 8, 2))
                throw new InvalidOperationException("Update local Commandments to 0.59.0 or newer: Codex duplicate numbering requires Forge Setup technique 1.8.2.");
            if (audio && version < new Version(1, 8, 0))
                throw new InvalidOperationException("Update local Commandments to 0.58.0 or newer: actual-audio analysis requires Forge Setup technique 1.8.0.");
            string naming = CommandmentsIntegration.ReadLocalDocument("GeurtsTechniques/GeurtsNamingTechnique.md");
            var namingVersion = Regex.Match(naming, @"(?m)^\*\*Version:\*\* (?<value>\d+\.\d+\.\d+)\r?$");
            if (!naming.Contains("TYPE_Category_Description") || !namingVersion.Success || !Version.TryParse(namingVersion.Groups["value"].Value, out var namedVersion) || namedVersion < new Version(0, 1, 6))
                throw new InvalidOperationException("Update local Naming guidance to 0.1.6 or newer for unpadded zero-based numbers.");
        }
        /// <summary>Proposes a reviewed base filename for one eligible imported asset.</summary>
        /// <param name="path">Project-relative source asset path.</param>
        /// <param name="rules">Reviewed naming source and classification rules.</param>
        /// <returns>The proposed name without an extension.</returns>
        internal static string Suggest(string path, AngelsRenameRules rules)
        {
            (rules ?? throw new ArgumentNullException(nameof(rules))).Validate();
            ForgeProjectPaths.SafePath(AngelsOperations.ProjectRoot, path);
            if (AngelsAssetMoves.ProtectedLocation(path) || !path.StartsWith("Assets/", StringComparison.Ordinal) || AssetDatabase.IsValidFolder(path))
                throw new InvalidOperationException("Vendor, generated, package and special-folder content is excluded from naming.");
            string prefix = Prefix(path, rules);
            string original = Path.GetFileNameWithoutExtension(path);
            if (rules.Source == ANGELS_NAMING_SOURCE.CODEX)
            {
                // Keep classification errors visible before reporting the filename-preview boundary.
                AngelsAssetClassification.Types(path);
                throw new InvalidOperationException("Codex names are resolved asynchronously by the future-import pipeline. This preview only formats filenames.");
            }

            string existing = ExistingFilename(original, prefix);
            if (existing != null) return existing;
            var words = Regex.Split(original, @"[^A-Za-z0-9]+").Where(word => word.Length > 0).ToArray();
            if (words.Length == 0 || words.Any(AngelsRenameRules.Placeholder) || !char.IsLetter(words[0][0]))
                throw new InvalidOperationException("The filename does not establish a concrete description beginning with a letter.");
            string description = string.Concat(words.Select(word => char.ToUpperInvariant(word[0]) + word.Substring(1)));
            string proposed = prefix + "_" + rules.Category + "_" + description;
            if (!_structured.IsMatch(proposed)) throw new InvalidOperationException("The proposed name does not satisfy Commandments naming rules.");
            return proposed;
        }
        /// <summary>Returns a retained filename in local mode or validates classification for deferred Codex naming.</summary>
        /// <param name="path">Project-relative source asset path.</param>
        /// <param name="rules">Reviewed naming source and classification rules.</param>
        /// <returns>The retained name, or null when a name still needs to be generated.</returns>
        internal static string ExistingName(string path, AngelsRenameRules rules)
        {
            if (rules.Source == ANGELS_NAMING_SOURCE.CODEX)
            {
                AngelsAssetClassification.Types(path);
                return null;
            }

            string prefix = Prefix(path, rules);
            return ExistingFilename(Path.GetFileNameWithoutExtension(path), prefix);
        }

        /// <summary>Retains a concrete structured filename and normalizes its optional legacy numeric padding.</summary>
        /// <param name="original">Existing filename without an extension.</param>
        /// <param name="prefix">Type prefix already confirmed for this asset.</param>
        /// <returns>The reviewed structured filename, or null for an eligible unstructured name.</returns>
        private static string ExistingFilename(string original, string prefix)
        {
            if (_sourceStructured.IsMatch(original))
            {
                string[] parts = original.Split('_');
                if (parts[0] != prefix) throw new InvalidOperationException("The existing structured name conflicts with the reviewed asset kind; rename it through a separate authored review.");
                if (AngelsRenameRules.Placeholder(parts[1]) || AngelsRenameRules.Placeholder(parts[2]))
                    throw new InvalidOperationException("The existing name contains a placeholder; choose a concrete authored identity.");

                // The structural check already guarantees that the optional suffix is decimal.
                return parts.Length == 4 ? string.Join("_", parts, 0, 3) + "_" + UnpaddedNumber(parts[3]) : original;
            }
            if (Regex.IsMatch(original, @"^[A-Z][A-Z0-9]*_") || Regex.IsMatch(original, @"^(?:MAT|TEX|SPR|IMG|SND|MUS|VO|AMB|ANIM|ACTRL|AOVR)_", RegexOptions.IgnoreCase) ||
                original.Any(character => character > 127) || original.Contains("(") || original.Contains(")"))
                throw new InvalidOperationException("Legacy prefixes, non-ASCII identities and generated duplicate suffixes need a separately authored name.");
            return null;
        }
        /// <summary>Retrieves a validated version suffix from a compatible existing structured name.</summary>
        /// <param name="path">Project-relative source asset path.</param>
        /// <returns>The unpadded version, or null when no eligible version is present.</returns>
        internal static string ExistingVersionNumber(string path)
        {
            string original = Path.GetFileNameWithoutExtension(path);
            string[] parts = original.Split('_');
            return parts.Length == 4 && _sourceStructured.IsMatch(original) && original.Length <= 134 &&
                AngelsAssetClassification.Types(path).Contains(parts[0]) && parts[1].Length <= 40 &&
                !AngelsRenameRules.Placeholder(parts[1]) && ValidDescription(parts[2]) ? UnpaddedNumber(parts[3]) : null;
        }
        /// <summary>Removes leading zeros without parsing the authored decimal text as an integer.</summary>
        /// <param name="number">Decimal version text.</param>
        /// <returns>The unpadded decimal text, including zero for an all-zero suffix.</returns>
        internal static string UnpaddedNumber(string number)
        {
            string result = number.TrimStart('0');
            return result.Length == 0 ? "0" : result;
        }
        /// <summary>Checks the bounded concrete description required for Codex naming results.</summary>
        /// <param name="description">Proposed description segment.</param>
        /// <returns>True for an eligible structured description.</returns>
        internal static bool ValidDescription(string description) => description != null && Regex.IsMatch(description, @"^[A-Z][A-Za-z0-9]{0,79}$") &&
            !AngelsRenameRules.Placeholder(description) && !Regex.IsMatch(description, @"^(?:Asset|Image|Texture|Material|Unknown|Untitled)[0-9]*$", RegexOptions.IgnoreCase);
        /// <summary>Rejects Codex filenames that conflict with the reviewed asset kind or naming bounds.</summary>
        /// <param name="path">Project-relative source asset path.</param>
        /// <param name="rules">Reviewed naming source and classification rules.</param>
        /// <param name="name">Proposed base filename.</param>
        internal static void ValidateCodexName(string path, AngelsRenameRules rules, string name)
        {
            string[] parts = (name ?? "").Split('_');
            if (rules.Source != ANGELS_NAMING_SOURCE.CODEX || !_structured.IsMatch(name ?? "") || name.Length > 134 || (parts.Length != 3 && parts.Length != 4) ||
                !AngelsAssetClassification.Types(path).Contains(parts[0]) || parts[1].Length > 40 || AngelsRenameRules.Placeholder(parts[1]) || !ValidDescription(parts[2]))
                throw new InvalidOperationException("Codex's proposed type, category or description violates the registered kind or concrete naming rules.");
        }
        /// <summary>Classifies a supported asset using its Unity type and reviewed semantic purpose.</summary>
        /// <param name="path">Project-relative source asset path.</param>
        /// <param name="rules">Reviewed image and audio purpose choices.</param>
        /// <returns>The corresponding registered type prefix.</returns>
        internal static string Prefix(string path, AngelsRenameRules rules)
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

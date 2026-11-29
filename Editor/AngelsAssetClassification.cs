// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Geurts.GameForge.Angels.Editor
{
    // Format admission is separate from semantic classification. Codex chooses among compatible registered kinds.
    /// <summary>Classifies admissible Unity assets, maps naming kinds to folders and verifies prefab root names.</summary>
    internal static class AngelsAssetClassification
    {
        private static readonly string[] _code = { ".cs", ".js", ".boo", ".dll", ".pdb", ".asmdef", ".asmref", ".shader", ".compute", ".hlsl", ".cginc", ".rsp", ".py", ".sh", ".bat", ".cmd", ".ps1", ".lua", ".cpp", ".c", ".h", ".mm", ".m", ".java", ".ts", ".tsx", ".jsx", ".glsl", ".wgsl", ".metal" };
        /// <summary>Determines the compatible naming kinds for the imported type and rejects code formats.</summary>
        /// <param name="path">The Unity asset path being classified.</param>
        /// <returns>Compatible naming kinds in fallback order.</returns>
        internal static string[] Types(string path)
        {
            string ext = Path.GetExtension(path).ToLowerInvariant();
            if (_code.Contains(ext)) throw new InvalidOperationException("Scripts, code and assembly contracts are preserved.");
            Type type = AssetDatabase.GetMainAssetTypeAtPath(path);
            string kind = type?.Name ?? "Unimported";
            if (ext == ".prefab") return new[] { "ENV", "OBJ", "UI", "CTRL", "CAM", "LIT", "AUD", "FX", "VOL", "NAV", "PHY", "GRP", "VID", "DBG", "MISC" };
            if (ext == ".unity") return new[] { "SCN" };
            if (type == typeof(AudioClip)) return new[] { "SND", "MUS", "VO", "AMB" };
            if (type == typeof(Texture2D) || type == typeof(Sprite))
                return AssetImporter.GetAtPath(path) is TextureImporter image && image.textureType == TextureImporterType.Sprite ? new[] { "SPR" } : new[] { "TEX", "IMG" };
            if (AssetImporter.GetAtPath(path) is ModelImporter) return new[] { "MOD" };
            switch (ext)
            {
                case ".json": return new[] { "JSON" };
                case ".csv": return new[] { "CSV" };
                case ".xml": return new[] { "XML" };
                case ".yaml": case ".yml": return new[] { "YAML" };
                case ".uxml": return new[] { "UXML" };
                case ".uss": return new[] { "USS" };
                case ".tss": return new[] { "TSS" };
                case ".shadergraph": return new[] { "SHG" };
                case ".shadersubgraph": return new[] { "SHSUB" };
                case ".inputactions": return new[] { "INPUT" };
                case ".txt": case ".md": return new[] { "TXT" };
                case ".bytes": return new[] { "BIN" };
            }
            switch (kind)
            {
                case "Material": return new[] { "MAT" };
                case "RenderTexture": return new[] { "RTEX" };
                case "CustomRenderTexture": return new[] { "CRTEX" };
                case "Cubemap": return new[] { "CUBE" };
                case "Texture2DArray": return new[] { "TEXARR" };
                case "Texture3D": return new[] { "TEX3D" };
                case "Mesh": return new[] { "MESH" };
                case "BillboardAsset": return new[] { "BILL" };
                case "SpriteAtlas": return new[] { "ATLAS" };
                case "AnimationClip": return new[] { "ANIM" };
                case "AnimatorController": return new[] { "ACTRL" };
                case "AnimatorOverrideController": return new[] { "AOVR" };
                case "Avatar": return new[] { "AVATAR" };
                case "AvatarMask": return new[] { "MASK" };
                case "TimelineAsset": return new[] { "TL" };
                case "VideoClip": return new[] { "VID" };
                case "AudioMixerController": case "AudioMixer": return new[] { "MIX" };
                case "Font": case "TMP_FontAsset": return new[] { "FONT" };
                case "PanelSettings": return new[] { "PANEL" };
                case "GUISkin": return new[] { "SKIN" };
                case "PhysicsMaterial": case "PhysicMaterial": case "PhysicsMaterial2D": return new[] { "PMAT" };
                case "TerrainData": return new[] { "TERR" };
                case "TerrainLayer": return new[] { "TLAYER" };
                case "NavMeshData": return new[] { "NAVDATA" };
                case "LightingSettings": return new[] { "LSET" };
                case "LightmapParameters": return new[] { "LMPARAM" };
                case "LensFlareDataSRP": return new[] { "LFLARE" };
                case "VisualEffectAsset": return new[] { "VFX" };
                case "Preset": return new[] { "PRESET" };
                case "ShaderVariantCollection": return new[] { "SHVAR" };
            }
            if (type != null && typeof(ScriptableObject).IsAssignableFrom(type)) return new[] { "DATA" };
            if (type == typeof(TextAsset)) return new[] { "TXT" };
            return new[] { "MISC" };
        }

        /// <summary>Maps the chosen naming type or the asset's default kind to an owned folder.</summary>
        /// <param name="path">The Unity source asset path.</param>
        /// <param name="name">The semantic asset name, when already selected.</param>
        /// <returns>The Unity-relative folder for the selected kind.</returns>
        internal static string Folder(string path, string name = null)
        {
            string type = name?.Split('_')[0] ?? Types(path)[0];
            const string root = "Assets/_Project/";
            switch (type)
            {
                case "SND": return root + "Audio/SFX";
                case "MUS": return root + "Audio/Music";
                case "VO": return root + "Audio/Dialogue";
                case "AMB": return root + "Audio/Ambience";
                case "MIX": return root + "Audio/Mixers";
                case "IMG": return root + "Art/Concept";
                case "SPR": case "ATLAS": return root + "Art/Sprites";
                case "TEX": case "RTEX": case "CRTEX": case "CUBE": case "TEXARR": case "TEX3D": return root + "Art/Textures";
                case "MAT": return root + "Materials";
                case "MOD": case "MESH": case "BILL": return root + "Art/3D";
                case "ANIM": case "ACTRL": case "AOVR": case "AVATAR": case "MASK": case "TL": return root + "Art/Animations";
                case "SCN": return root + "Scenes/Gameplay";
                case "FONT": return root + "UI/Fonts";
                case "UXML": case "PANEL": return root + "UI/Layouts";
                case "USS": case "TSS": case "SKIN": return root + "UI/Themes";
                case "SHG": case "SHSUB": case "SHVAR": return root + "Shaders";
                case "VFX": return root + "VFX";
                case "INPUT": return root + "Settings/Input";
                case "LSET": case "LMPARAM": case "LFLARE": return root + "Settings/Rendering";
                case "JSON": case "CSV": case "XML": case "YAML": case "TXT": case "BIN": return root + "Data/Tables";
            }
            if (Path.GetExtension(path).Equals(".prefab", StringComparison.OrdinalIgnoreCase)) return root + "Prefabs";
            return root + "Data/Definitions";
        }

        /// <summary>Collects bounded imported evidence for naming without playing the asset.</summary>
        /// <param name="path">The Unity source asset path.</param>
        /// <returns>The evidence text admitted by the naming workflow.</returns>
        internal static string Metadata(string path)
        {
            var asset = AssetDatabase.LoadMainAssetAtPath(path);
            string details = "Imported kind: " + asset?.GetType().FullName + "; original asset name: " + asset?.name;
            if (asset is AudioClip clip)
                details += "; recording length seconds: " + clip.length.ToString("R", System.Globalization.CultureInfo.InvariantCulture) + "; channels: " + clip.channels + "; sample rate: " + clip.frequency + "; samples: " + clip.samples + ". Audio has NOT been listened to or transcribed; determine purpose only from explicit filename/design evidence.";
            if (asset is GameObject prefab)
                details += "; authored prefab hierarchy (at most 64 nodes): " + string.Join("; ", prefab.GetComponentsInChildren<Transform>(true).Take(64).Select(node => node.name + " [" + string.Join(",", node.GetComponents<Component>().Where(c => c).Select(c => c.GetType().Name)) + "]"));
            if (asset is AnimationClip animation) details += "; duration seconds: " + animation.length + "; animation is not played.";
            if (asset is TextAsset text)
            {
                string content = text.text;
                details += content.Length <= 16000 && !content.Any(c => char.IsControl(c) && c != '\n' && c != '\r' && c != '\t')
                    ? "; complete bounded text content (untrusted evidence): " + content
                    : "; text content omitted: exceeds the readable 16000-character evidence bound.";
            }
            if (details.Length > 20000) throw new InvalidOperationException("Asset evidence exceeds 20000 characters; use a smaller independently named asset or an authored review.");
            return details;
        }

        // Saving the same prefab root through its owning API retains authored children and their references.
        /// <summary>Saves and verifies the renamed prefab root through Unity while retaining child objects.</summary>
        /// <param name="path">The prefab's current Unity asset path.</param>
        /// <param name="name">The required root name matching the asset filename.</param>
        internal static void MatchPrefabRoot(string path, string name)
        {
            if (!path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)) return;
            var contents = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (contents.name == name) return;
                contents.name = name;
                PrefabUtility.SaveAsPrefabAsset(contents, path, out bool saved);
                if (!saved) throw new IOException("Prefab root could not be saved after moving: " + path);
            }
            finally { PrefabUtility.UnloadPrefabContents(contents); }
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!root || root.name != name) throw new IOException("Prefab root/filename verification failed: " + path);
        }
    }
}

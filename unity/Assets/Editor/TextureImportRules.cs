using System;
using UnityEditor;
using UnityEngine;

namespace HollowLaws.EditorTools
{
    /// <summary>
    /// Texture import presets per asset class (research/07 section 3.9, block sizes from research/10 and
    /// raw/stage6_7 B5: ASTC 4x4 = 8 bpp, 5x5 = 5.12, 6x6 = 3.56, 8x8 = 2). Applied automatically to every texture
    /// imported under Assets/Art, so nobody has to remember the settings. Android and iOS both get ASTC.
    ///
    /// Classes come from the folder; the map kind comes from the file-name suffix:
    ///   Art/UI/Clues/**                  clue paper and prints (3D inspect): 4x4, mipmaps, max 1024
    ///   Art/UI/**                        UI: 4x4, no mipmaps, max 2048
    ///   Art/Characters/People/** *_Body_* story people's faces and hands: 5x5, max 2048 (PeopleSetup's mip group "People":
    ///                                    High/Ultra 2048, Mid/Low 1024)
    ///   Art/Characters/**  *_Face*       faces: 4x4 (read up close in the hub)
    ///   Art/Characters/**  T_FPArms*     first-person arms (hero, always on screen): 5x5, max 2048
    ///   Art/Characters/**                characters: 6x6, max 1024
    ///   Art/Monsters/**                  monsters: 6x6, max 2048 (the silhouette is the game)
    ///   Art/Environment/**               environment: 6x6, max 1024
    ///   Art/Props/**                     props: 6x6, max 512
    ///   Art/VFX/**                       VFX and fog: 8x8, max 512 (soft gradients hide blocks)
    ///   *_N / *_Normal                   normal maps: one step finer than the class (6x6 becomes 5x5)
    ///   *_ORM / *_Mask / *_MS            packed masks: linear (not sRGB); _MS is URP's metallic (R) / smoothness (A)
    /// </summary>
    public static class TextureImportRules
    {
        public const string Root = "Assets/Art/";

        public enum Kind { Color, Normal, Mask }

        public sealed class Rule
        {
            public string Class = "";
            public Kind Kind;
            public TextureImporterFormat Format;
            public int MaxSize;
            public bool Mipmaps = true;
            public bool Sprite;
        }

        /// <summary>The rule for an asset path, or null for textures outside Assets/Art (generated or third-party).</summary>
        public static Rule For(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath) || !assetPath.StartsWith(Root, StringComparison.Ordinal)) return null;
            string rel = assetPath.Substring(Root.Length);
            string folder = rel.Contains("/") ? rel.Substring(0, rel.IndexOf('/')) : "";
            string name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            var kind = HasSuffix(name, "_N") || HasSuffix(name, "_Normal") ? Kind.Normal
                : HasSuffix(name, "_ORM") || HasSuffix(name, "_Mask") || HasSuffix(name, "_MS") ? Kind.Mask
                : Kind.Color;

            Rule r;
            if (rel.StartsWith("UI/Clues/", StringComparison.Ordinal))   // paper and prints held up to the eye: sharp, mipmapped surfaces
                return new Rule { Class = "clue", Kind = Kind.Color, Format = TextureImporterFormat.ASTC_4x4, MaxSize = 1024, Mipmaps = true };
            switch (folder)
            {
                case "UI": return new Rule { Class = "ui", Kind = Kind.Color, Format = TextureImporterFormat.ASTC_4x4, MaxSize = 2048, Mipmaps = false, Sprite = true };
                case "Characters":
                    r = rel.StartsWith("Characters/People/", StringComparison.Ordinal) && name.IndexOf("_Body_", StringComparison.Ordinal) >= 0
                        ? new Rule { Class = "person_face", Format = TextureImporterFormat.ASTC_5x5, MaxSize = 2048 }   // met face to face; Mid/Low read 1024 (mip group People)
                        : name.IndexOf("_Face", StringComparison.Ordinal) >= 0
                        ? new Rule { Class = "face", Format = TextureImporterFormat.ASTC_4x4, MaxSize = 1024 }
                        : name.StartsWith("T_FPArms", StringComparison.Ordinal)        // your own hands fill the screen all game
                            ? new Rule { Class = "fp_arms", Format = TextureImporterFormat.ASTC_5x5, MaxSize = 2048 }
                            : new Rule { Class = "character", Format = TextureImporterFormat.ASTC_6x6, MaxSize = 1024 };
                    break;
                case "Monsters": r = new Rule { Class = "monster", Format = TextureImporterFormat.ASTC_6x6, MaxSize = 2048 }; break;
                case "Environment": r = new Rule { Class = "environment", Format = TextureImporterFormat.ASTC_6x6, MaxSize = 2048 }; break;   // 2K photoscans (Low quality halves it: globalTextureMipmapLimit 1)
                case "Props": r = new Rule { Class = "prop", Format = TextureImporterFormat.ASTC_6x6, MaxSize = 1024 }; break;           // scanned props: 1024 on phones (small objects; keeps the APK and memory down)
                case "VFX": r = new Rule { Class = "vfx", Format = TextureImporterFormat.ASTC_8x8, MaxSize = 512 }; break;
                default: r = new Rule { Class = "other", Format = TextureImporterFormat.ASTC_6x6, MaxSize = 1024 }; break;
            }
            r.Kind = kind;
            if (kind == Kind.Normal) r.Format = Finer(r.Format);
            return r;
        }

        private static bool HasSuffix(string name, string suffix) => name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase);

        private static TextureImporterFormat Finer(TextureImporterFormat f) => f switch
        {
            TextureImporterFormat.ASTC_8x8 => TextureImporterFormat.ASTC_6x6,
            TextureImporterFormat.ASTC_6x6 => TextureImporterFormat.ASTC_5x5,
            _ => TextureImporterFormat.ASTC_4x4,
        };

        public static void ApplyTo(TextureImporter importer, Rule rule)
        {
            importer.textureType = rule.Sprite ? TextureImporterType.Sprite : rule.Kind == Kind.Normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = rule.Kind == Kind.Color;
            importer.mipmapEnabled = rule.Mipmaps;
            importer.streamingMipmaps = rule.Mipmaps;
            importer.anisoLevel = rule.Sprite ? 0 : 2; // bilinear + 2x aniso (raw/stage_story_art_audio: filtering is up to half the GPU energy)
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = rule.MaxSize;
            // cut-out hair and veil: smaller mips keep the strands' coverage instead of thinning into pixel noise
            string file = System.IO.Path.GetFileNameWithoutExtension(importer.assetPath);
            importer.mipMapsPreserveCoverage = file.IndexOf("Hair", StringComparison.Ordinal) >= 0 || file.EndsWith("_AM", StringComparison.Ordinal);
            if (importer.mipMapsPreserveCoverage) importer.alphaTestReferenceValue = 0.4f;
            foreach (var platform in new[] { "Android", "iPhone" })
                importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
                {
                    name = platform,
                    overridden = true,
                    maxTextureSize = rule.MaxSize,
                    format = rule.Format,
                    compressionQuality = (int)TextureCompressionQuality.Normal,
                });
        }
    }

    /// <summary>Applies <see cref="TextureImportRules"/> to every texture imported under Assets/Art.</summary>
    public sealed class TextureImportPostprocessor : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            var rule = TextureImportRules.For(assetPath);
            if (rule != null) TextureImportRules.ApplyTo((TextureImporter)assetImporter, rule);
            // light cookies (the torch's beam pattern): clamped, single channel, no compression artefacts in the pool
            if (assetPath.EndsWith("_Cookie.png", System.StringComparison.OrdinalIgnoreCase))
            {
                var ti = (TextureImporter)assetImporter;
                ti.textureType = TextureImporterType.Cookie;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.mipmapEnabled = true;
                ti.alphaSource = TextureImporterAlphaSource.FromGrayScale;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
            }
        }
    }
}

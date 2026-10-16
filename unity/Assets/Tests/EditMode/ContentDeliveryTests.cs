using System.IO;
using System.Linq;
using HollowLaws.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEngine;

namespace HollowLaws.Tests
{
    /// <summary>Day 30: texture presets apply on import, and each map is its own Addressables bundle.</summary>
    public class ContentDeliveryTests
    {
        private const string TestFolder = "Assets/Art/Props/_ImportTest";

        [TestCase("Assets/Art/UI/hud_icons.png", "ui", TextureImporterFormat.ASTC_4x4, 2048)]
        [TestCase("Assets/Art/Characters/warden_body.png", "character", TextureImporterFormat.ASTC_6x6, 1024)]
        [TestCase("Assets/Art/Characters/warden_Face_albedo.png", "face", TextureImporterFormat.ASTC_4x4, 1024)]
        [TestCase("Assets/Art/Characters/Textures/T_FPArms_A.png", "fp_arms", TextureImporterFormat.ASTC_5x5, 2048)]
        [TestCase("Assets/Art/Characters/Textures/T_FPArms_N.png", "fp_arms", TextureImporterFormat.ASTC_4x4, 2048)]
        [TestCase("Assets/Art/Monsters/matron_albedo.png", "monster", TextureImporterFormat.ASTC_6x6, 2048)]
        [TestCase("Assets/Art/Monsters/matron_N.png", "monster", TextureImporterFormat.ASTC_5x5, 2048)]
        [TestCase("Assets/Art/Props/bucket_ORM.tga", "prop", TextureImporterFormat.ASTC_6x6, 1024)]
        [TestCase("Assets/Art/Environment/Textures/T_TileWall_A.png", "environment", TextureImporterFormat.ASTC_6x6, 2048)]
        [TestCase("Assets/Art/VFX/fog_soft.png", "vfx", TextureImporterFormat.ASTC_8x8, 512)]
        public void ClassesGetTheirBlockSize(string path, string cls, TextureImporterFormat format, int max)
        {
            var r = TextureImportRules.For(path);
            Assert.AreEqual(cls, r.Class);
            Assert.AreEqual(format, r.Format);
            Assert.AreEqual(max, r.MaxSize);
        }

        [Test]
        public void TexturesOutsideArtAreLeftAlone()
        {
            Assert.IsNull(TextureImportRules.For("Assets/Benchmarks/DarkCorridor/Lightmap-0_comp_light.exr"));
            Assert.IsNull(TextureImportRules.For("Packages/com.unity.render-pipelines.universal/Textures/x.png"));
        }

        [Test]
        public void ANewTextureGetsThePresetAutomatically()
        {
            Directory.CreateDirectory(TestFolder);
            string path = TestFolder + "/crate_N.png";
            try
            {
                var tex = new Texture2D(64, 64);
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                Assert.AreEqual(TextureImporterType.NormalMap, importer.textureType);
                Assert.IsFalse(importer.sRGBTexture);
                foreach (var platform in new[] { "Android", "iPhone" })
                {
                    var s = importer.GetPlatformTextureSettings(platform);
                    Assert.IsTrue(s.overridden, platform);
                    Assert.AreEqual(TextureImporterFormat.ASTC_5x5, s.format, platform);
                    Assert.AreEqual(1024, s.maxTextureSize, platform);
                }
            }
            finally
            {
                AssetDatabase.DeleteAsset(TestFolder);
                if (!AssetDatabase.GetSubFolders("Assets/Art/Props").Any()) AssetDatabase.DeleteAsset("Assets/Art/Props");
                if (!AssetDatabase.GetSubFolders("Assets/Art").Any() && !Directory.EnumerateFiles("Assets/Art").Any(f => !f.EndsWith(".meta"))) AssetDatabase.DeleteAsset("Assets/Art");
            }
        }

        [Test]
        public void EachMapIsItsOwnBundleAndTheBuildHoldsOnlyBoot()
        {
            MapContent.Register();
            CollectionAssert.AreEqual(new[] { MapContent.BootScenePath }, EditorBuildSettings.scenes.Select(s => s.path).ToArray());
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            Assert.IsNotNull(settings);
            var groups = MapContent.Maps.Where(m => !m.Separate).Select(m =>
            {
                var entry = settings.FindAssetEntry(AssetDatabase.AssetPathToGUID(m.ScenePath));
                Assert.IsNotNull(entry, m.ScenePath + " is not addressable");
                Assert.AreEqual(m.Key, entry.address);
                StringAssert.StartsWith("map.", entry.address);
                return entry.parentGroup;
            }).ToList();
            Assert.AreEqual(groups.Count, groups.Distinct().Count(), "two maps share a group (so a bundle)");
            foreach (var g in groups) Assert.AreEqual(1, g.entries.Count, g.Name + " holds more than its map scene");
            // streamed maps (Harrow Court: a core and its level sections) share a group that bundles each scene apart
            // (scenes the builder has not made yet are skipped: HarrowBuilder makes them, MapContent registers what exists)
            foreach (var m in MapContent.Maps.Where(m => m.Separate && File.Exists(m.ScenePath)))
            {
                var entry = settings.FindAssetEntry(AssetDatabase.AssetPathToGUID(m.ScenePath));
                Assert.IsNotNull(entry, m.ScenePath + " is not addressable");
                Assert.AreEqual(m.Key, entry.address);
                StringAssert.StartsWith("map.", entry.address);
                Assert.IsFalse(groups.Contains(entry.parentGroup), m.ScenePath + " shares a group with a whole map");
                Assert.AreEqual(UnityEditor.AddressableAssets.Settings.GroupSchemas.BundledAssetGroupSchema.BundlePackingMode.PackSeparately,
                    entry.parentGroup.GetSchema<UnityEditor.AddressableAssets.Settings.GroupSchemas.BundledAssetGroupSchema>().BundleMode, m.Group);
            }
        }
    }
}

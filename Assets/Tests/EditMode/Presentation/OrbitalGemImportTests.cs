using System;
using System.IO;
using System.Security.Cryptography;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace Match3.Presentation.Tests
{
    public class OrbitalGemImportTests
    {
        private const string Root = "Assets/Art/Tiles/PrismaticEnergy/";

        // Pin the reviewed file pairs so swapping two equally sized motifs also fails.
        [TestCase("Red", "ab5de9add4e03db586295c42fa02a42360fb91f48c2c63cbbf17dcbcbb1839e2",
            "1c6e77e77f1f2f582f509ebac57b337c4a46ce4ae728bbc2d11cf79607ad8422")]
        [TestCase("Green", "63a35e7281f60226f23ca05dd558eb351bccdcf79c5885ad093b2e227fa73fce",
            "414067567f4725378bed41628bf1ef35041c7959f77244ade07905dee31c7919")]
        [TestCase("Blue", "acb83c791ad9f83e1c9816689f159bb113f6a775845cfc664ea730c6f93f46d6",
            "4da39fe5f4b82c443c2fc358aaed0136fab94871d2bad3738f993d1087447464")]
        [TestCase("Yellow", "bd945131777ee695c3bd7c774cfab2d3cceeeb04d6df6c000df76844ce1a92a6",
            "222683abd90d2f67d207b25cfe4f595d8e75abec6a15714c1fd6de49f4a2f967")]
        [TestCase("Purple", "c892b8f2e327e7432f2cf8ffdfa3a470964c6d9dfeb66151d0250fa174209f64",
            "35847a2e70d2eb8973d4905e837f216efd47d22af4985ed6c614e74c19b516bb")]
        [TestCase("Orange", "4e5678f6759897d9a9dfb7e8a94bb1cb09d9691a3c3b0ab4b8e1164771591304",
            "8d4e2a8e13b760e71c2c96dd63a0035ece75eb56d2297cac55a9755b4600bb42")]
        public void OrbitalGem_PreservesSourceAndApprovedImport(string name, string originalHash, string orbitalHash)
        {
            string original = Root + "Normal/" + name + ".png";
            string orbital = Root + "Orbital/" + name + ".png";
            Assert.That(FileHash(original), Is.EqualTo(originalHash));
            Assert.That(FileHash(orbital), Is.EqualTo(orbitalHash));

            var source = (TextureImporter)AssetImporter.GetAtPath(original);
            var importer = (TextureImporter)AssetImporter.GetAtPath(orbital);
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(orbital);
            var reference = AssetDatabase.LoadAssetAtPath<Sprite>(original);
            Assert.That(sprite, Is.Not.Null);
            Assert.That(reference, Is.Not.Null);

            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            Assert.That(new Vector2Int(width, height), Is.EqualTo(new Vector2Int(512, 512)));
            Assert.That(importer.textureType, Is.EqualTo(TextureImporterType.Sprite));
            Assert.That(importer.spriteImportMode, Is.EqualTo(SpriteImportMode.Single));
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            Assert.That(settings.spriteMeshType, Is.EqualTo(SpriteMeshType.Tight));
            Assert.That(settings.spriteAlignment, Is.EqualTo((int)SpriteAlignment.Center));
            Assert.That(sprite.rect, Is.EqualTo(new Rect(0, 0, 512, 512)));
            Assert.That(sprite.pivot, Is.EqualTo(new Vector2(256, 256)));
            Assert.That(sprite.pixelsPerUnit, Is.EqualTo(512f));
            Assert.That(sprite.bounds.center, Is.EqualTo(Vector3.zero));
            Assert.That((Vector2)sprite.bounds.size, Is.EqualTo(Vector2.one));
            Assert.That(sprite.vertices, Is.EqualTo(reference.vertices));
            Assert.That(sprite.triangles, Is.EqualTo(reference.triangles));
            Assert.That(sprite.GetPhysicsShapeCount(), Is.EqualTo(reference.GetPhysicsShapeCount()));

            var texture = sprite.texture;
            Assert.That(new Vector2Int(texture.width, texture.height), Is.EqualTo(new Vector2Int(width, height)));
            Assert.That(importer.sRGBTexture, Is.True);
            Assert.That(importer.alphaIsTransparency, Is.True);
            Assert.That(importer.npotScale, Is.EqualTo(TextureImporterNPOTScale.None));
            Assert.That(texture.wrapMode, Is.EqualTo(TextureWrapMode.Clamp));
            Assert.That(texture.filterMode, Is.EqualTo(FilterMode.Trilinear));
            Assert.That(texture.mipMapBias, Is.Zero);
            Assert.That(importer.mipmapEnabled, Is.True);
            Assert.That(texture.mipmapCount, Is.EqualTo(10));
            Assert.That(importer.isReadable, Is.False);
            Assert.That(texture.isReadable, Is.False);

            // Android inherits the default. An explicit RGBA32 override would hide configuration drift.
            var defaults = importer.GetDefaultPlatformTextureSettings();
            Assert.That(defaults.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));
            Assert.That(defaults.textureCompression, Is.EqualTo(source.textureCompression));
            Assert.That(defaults.format, Is.EqualTo(TextureImporterFormat.Automatic));
            Assert.That(defaults.crunchedCompression, Is.False);
            Assert.That(importer.GetPlatformTextureSettings("Android").overridden, Is.False);
            Assert.That(importer.GetAutomaticFormat("Android"), Is.EqualTo(source.GetAutomaticFormat("Android")));
            Assert.That(importer.GetAutomaticFormat("Android"), Is.EqualTo(TextureImporterFormat.RGBA32));
            if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android)
            {
                Assert.That(texture.format, Is.EqualTo(TextureFormat.RGBA32));
                Assert.That(texture.graphicsFormat, Is.EqualTo(GraphicsFormat.R8G8B8A8_SRGB));
            }
        }

        private static string FileHash(string path)
        {
            using var sha = SHA256.Create();
            using var file = File.OpenRead(path);
            return BitConverter.ToString(sha.ComputeHash(file)).Replace("-", "").ToLowerInvariant();
        }
    }
}

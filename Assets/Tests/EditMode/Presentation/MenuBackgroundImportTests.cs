using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace Match3.Presentation.Tests
{
    // Phase 18.5: the Main Menu illustration imports exactly like the gameplay background, so the shared
    // top-anchored cover fit shows the same source rows, and Android keeps it uncompressed (no banding).
    public class MenuBackgroundImportTests
    {
        private const string MenuPath = "Assets/Art/Backgrounds/MenuBackground.png";
        private const string GameplayPath = "Assets/Art/Backgrounds/GameplayBackground.png";

        [TestCase(MenuPath)]
        [TestCase(GameplayPath)]
        public void Background_IsAnOpaque720x1560TextureWithoutMipmaps_AndUncompressedOnAndroid(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            Assert.That(importer, Is.Not.Null, path);
            Assert.That(texture, Is.Not.Null, path);

            importer.GetSourceTextureWidthAndHeight(out int sourceWidth, out int sourceHeight);
            Assert.That(new Vector2Int(sourceWidth, sourceHeight), Is.EqualTo(new Vector2Int(720, 1560)));
            Assert.That(new Vector2Int(texture.width, texture.height), Is.EqualTo(new Vector2Int(720, 1560)));
            Assert.That(texture.mipmapCount, Is.EqualTo(1));
            Assert.That(texture.isReadable, Is.False);

            Assert.That(importer.textureType, Is.EqualTo(TextureImporterType.Default));
            Assert.That(importer.sRGBTexture, Is.True);
            Assert.That(importer.mipmapEnabled, Is.False);
            Assert.That(importer.isReadable, Is.False);
            Assert.That(importer.npotScale, Is.EqualTo(TextureImporterNPOTScale.None));
            Assert.That(importer.wrapMode, Is.EqualTo(TextureWrapMode.Clamp));
            Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Bilinear));
            Assert.That(importer.alphaSource, Is.EqualTo(TextureImporterAlphaSource.None));
            Assert.That(importer.maxTextureSize, Is.EqualTo(2048));

            var android = importer.GetPlatformTextureSettings("Android");
            Assert.That(android.overridden, Is.True);
            Assert.That(android.format, Is.EqualTo(TextureImporterFormat.RGBA32));
            Assert.That(android.maxTextureSize, Is.EqualTo(2048));
            if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android)
                Assert.That(texture.graphicsFormat, Is.EqualTo(GraphicsFormat.R8G8B8A8_SRGB));
        }
    }
}

using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace Match3.Presentation.Tests
{
    public class BoardPanelImportTests
    {
        [Test]
        public void Panel_PreservesApprovedSpriteGeometryAndAndroidTexture()
        {
            const string path = "Assets/Art/Board/BoardPanel.png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            Assert.That(importer, Is.Not.Null);
            Assert.That(sprite, Is.Not.Null);

            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            Assert.That(new Vector2Int(width, height), Is.EqualTo(new Vector2Int(1368, 1368)));
            Assert.That(sprite.rect, Is.EqualTo(new Rect(0f, 0f, width, height)));
            Assert.That(sprite.pivot, Is.EqualTo(new Vector2(684f, 684f)));
            Assert.That(sprite.pixelsPerUnit, Is.EqualTo(120f));
            Assert.That(sprite.vertices, Has.Length.EqualTo(4));
            Assert.That(sprite.GetPhysicsShapeCount(), Is.Zero);

            Assert.That(importer.textureType, Is.EqualTo(TextureImporterType.Sprite));
            Assert.That(importer.spriteImportMode, Is.EqualTo(SpriteImportMode.Single));
            Assert.That(importer.npotScale, Is.EqualTo(TextureImporterNPOTScale.None));
            Assert.That(importer.sRGBTexture, Is.True);
            Assert.That(importer.wrapMode, Is.EqualTo(TextureWrapMode.Clamp));
            Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Bilinear));
            Assert.That(importer.mipmapEnabled, Is.False);
            Assert.That(importer.isReadable, Is.False);
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            Assert.That(settings.spriteMeshType, Is.EqualTo(SpriteMeshType.FullRect));
            Assert.That(settings.spriteAlignment, Is.EqualTo((int)SpriteAlignment.Center));
            Assert.That(settings.spriteGenerateFallbackPhysicsShape, Is.False);

            var android = importer.GetPlatformTextureSettings("Android");
            Assert.That(android.overridden, Is.True);
            Assert.That(android.format, Is.EqualTo(TextureImporterFormat.RGBA32));
            Assert.That(android.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));
            Assert.That(android.crunchedCompression, Is.False);
            Assert.That(android.maxTextureSize, Is.EqualTo(2048));

            var texture = sprite.texture;
            Assert.That(new Vector2Int(texture.width, texture.height), Is.EqualTo(new Vector2Int(width, height)));
            Assert.That(texture.mipmapCount, Is.EqualTo(1));
            Assert.That(texture.isReadable, Is.False);
            if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android)
            {
                Assert.That(texture.format, Is.EqualTo(TextureFormat.RGBA32));
                Assert.That(texture.graphicsFormat, Is.EqualTo(GraphicsFormat.R8G8B8A8_SRGB));
            }
        }
    }
}

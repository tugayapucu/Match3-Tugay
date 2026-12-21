using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Match3.Presentation.Tests
{
    // Phase 18.6.2: the generated special-effect textures import as 1-unit sprites without mipmaps, uncompressed on
    // Android (soft gradients would band), and the two effect materials use the unlit sprite shader with their texture.
    public class VfxAssetImportTests
    {
        [TestCase("Assets/Art/Vfx/VfxGlow.png", 128, 128)]
        [TestCase("Assets/Art/Vfx/VfxRing.png", 256, 256)]
        [TestCase("Assets/Art/Vfx/VfxStreak.png", 256, 64)]
        public void Texture_IsAOneUnitWideSprite_WithoutMipmaps_AndUncompressedOnAndroid(string path, int width, int height)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            Assert.That(importer, Is.Not.Null, path);
            Assert.That(sprite, Is.Not.Null, path);

            Assert.That(new Vector2Int(sprite.texture.width, sprite.texture.height), Is.EqualTo(new Vector2Int(width, height)));
            Assert.That(importer.textureType, Is.EqualTo(TextureImporterType.Sprite));
            Assert.That(importer.spriteImportMode, Is.EqualTo(SpriteImportMode.Single));
            Assert.That(importer.spritePixelsPerUnit, Is.EqualTo(width), "One unit wide, so scale is in cells.");
            Assert.That(sprite.bounds.size.x, Is.EqualTo(1f).Within(1e-5f));
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            Assert.That(settings.spriteMeshType, Is.EqualTo(SpriteMeshType.FullRect), "Stretched strips need a full quad.");
            Assert.That(importer.mipmapEnabled, Is.False);
            Assert.That(importer.wrapMode, Is.EqualTo(TextureWrapMode.Clamp));
            Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Bilinear));
            Assert.That(importer.alphaIsTransparency, Is.True);

            var android = importer.GetPlatformTextureSettings("Android");
            Assert.That(android.overridden, Is.True);
            Assert.That(android.format, Is.EqualTo(TextureImporterFormat.RGBA32));
            Assert.That(android.maxTextureSize, Is.EqualTo(256));
        }

        [TestCase("Assets/Art/Vfx/VfxParticle.mat", "Assets/Art/Vfx/VfxGlow.png")]
        [TestCase("Assets/Art/Vfx/VfxLine.mat", "Assets/Art/Vfx/VfxStreak.png")]
        public void Material_UsesTheUnlitSpriteShader_WithItsGeneratedTexture(string path, string texturePath)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            Assert.That(material, Is.Not.Null, path);
            Assert.That(material.shader.name, Is.EqualTo("Universal Render Pipeline/2D/Sprite-Unlit-Default"));
            Assert.That(AssetDatabase.GetAssetPath(material.mainTexture), Is.EqualTo(texturePath));
        }
    }
}

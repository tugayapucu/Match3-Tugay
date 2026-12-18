using NUnit.Framework;
using UnityEngine;

namespace Match3.Presentation.Tests
{
    public class GameplayButtonSpriteImportTests
    {
        [TestCase("Compact/Normal", 144, 224, 68, 256)]
        [TestCase("Compact/Highlighted", 144, 224, 68, 256)]
        [TestCase("Compact/Pressed", 144, 224, 68, 256)]
        [TestCase("Compact/Disabled", 144, 224, 68, 256)]
        [TestCase("Compact/Shadow", 288, 368, 140, 512)]
        [TestCase("Regular/Normal", 168, 272, 80, 512)]
        [TestCase("Regular/Highlighted", 168, 272, 80, 512)]
        [TestCase("Regular/Pressed", 168, 272, 80, 512)]
        [TestCase("Regular/Disabled", 168, 272, 80, 512)]
        [TestCase("Regular/Shadow", 336, 440, 164, 512)]
        [TestCase("Tall/Normal", 168, 288, 80, 512)]
        [TestCase("Tall/Highlighted", 168, 288, 80, 512)]
        [TestCase("Tall/Pressed", 168, 288, 80, 512)]
        [TestCase("Tall/Disabled", 168, 288, 80, 512)]
        [TestCase("Tall/Shadow", 336, 456, 164, 512)]
        // Phase 18.5: the Main Menu Play button's Primary palette on the Regular geometry (no shadow sprite).
        [TestCase("Primary/Normal", 168, 272, 80, 512)]
        [TestCase("Primary/Highlighted", 168, 272, 80, 512)]
        [TestCase("Primary/Pressed", 168, 272, 80, 512)]
        [TestCase("Primary/Disabled", 168, 272, 80, 512)]
        public void Sprite_KeepsTierHeightAndHorizontalCaps(
            string name, int width, int height, int horizontalBorder, int maxSize)
        {
            var border = new Vector4(horizontalBorder, 0, horizontalBorder, 0);
            CompactHudSpriteImportTests.AssertHudSpriteImport(
                "Assets/Art/Hud/Buttons/" + name + ".png", new Vector2(width, height), border, maxSize);
        }
    }
}

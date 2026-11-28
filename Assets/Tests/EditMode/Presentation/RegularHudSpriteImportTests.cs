using NUnit.Framework;
using UnityEngine;

namespace Match3.Presentation.Tests
{
    public class RegularHudSpriteImportTests
    {
        [TestCase("HudShell", 200, 880, 96, 96, 1024)]
        [TestCase("HudShellShadow", 536, 1216, 264, 0, 2048)]
        [TestCase("MissionWell", 136, 432, 64, 64, 512)]
        [TestCase("StatWell", 136, 192, 64, 64, 256)]
        [TestCase("GoalHalo", 320, 320, 0, 0, 512)]
        [TestCase("GemShadow", 352, 352, 0, 0, 512)]
        [TestCase("LevelRule", 340, 4, 0, 0, 512)]
        [TestCase("GoalTrack", 88, 56, 28, 0, 128)]
        [TestCase("GoalFill", 56, 48, 24, 0, 64)]
        public void Sprite_PreservesSourceSizeAndApprovedUiImportSettings(
            string name, int width, int height, int horizontalBorder, int verticalBorder, int maxSize)
        {
            string path = "Assets/Art/Hud/Regular/" + name + ".png";
            var border = new Vector4(horizontalBorder, verticalBorder, horizontalBorder, verticalBorder);
            CompactHudSpriteImportTests.AssertHudSpriteImport(path, new Vector2(width, height), border, maxSize);
        }
    }
}

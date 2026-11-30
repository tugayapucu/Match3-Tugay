using NUnit.Framework;
using UnityEngine;

namespace Match3.Presentation.Tests
{
    public class TallHudSpriteImportTests
    {
        [TestCase("HudShell", 200, 1400, 96, 96, 2048)]
        [TestCase("HudShellShadow", 536, 1736, 264, 0, 2048)]
        [TestCase("MissionWell", 136, 648, 64, 64, 1024)]
        [TestCase("StatWell", 136, 352, 64, 64, 512)]
        [TestCase("GoalHalo", 432, 432, 0, 0, 512)]
        [TestCase("GemShadow", 448, 448, 0, 0, 512)]
        [TestCase("GoalTrack", 104, 72, 36, 0, 128)]
        [TestCase("GoalFill", 72, 64, 32, 0, 128)]
        public void Sprite_PreservesSourceSizeAndApprovedUiImportSettings(
            string name, int width, int height, int horizontalBorder, int verticalBorder, int maxSize)
        {
            string path = "Assets/Art/Hud/Tall/" + name + ".png";
            var border = new Vector4(horizontalBorder, verticalBorder, horizontalBorder, verticalBorder);
            CompactHudSpriteImportTests.AssertHudSpriteImport(path, new Vector2(width, height), border, maxSize);
        }
    }
}

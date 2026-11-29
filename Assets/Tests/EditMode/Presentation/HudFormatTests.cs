using System;
using System.Globalization;
using System.Threading;
using Match3.Core;
using NUnit.Framework;

namespace Match3.Presentation.Tests
{
    public class HudFormatTests
    {
        [TestCase(0, "0")]
        [TestCase(7, "7")]
        [TestCase(22, "22")]
        [TestCase(222222, "222222")]
        [TestCase(1234567, "1234567")]
        public void Count_IsPlainDigits(int value, string expected)
        {
            Assert.That(HudFormat.Count(value), Is.EqualTo(expected));
        }

        [TestCase(6, "/ 6")]
        [TestCase(22, "/ 22")]
        [TestCase(1, "/ 1")]
        public void OutOf_PrefixesTheTotal(int total, string expected)
        {
            Assert.That(HudFormat.OutOf(total), Is.EqualTo(expected));
        }

        // Cultures that group digits or use another minus sign must not change the HUD.
        [TestCase("de-DE")]
        [TestCase("fr-FR")]
        [TestCase("tr-TR")]
        public void Formatting_IgnoresTheDeviceCulture(string cultureName)
        {
            CultureInfo previous = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo(cultureName);
                Assert.That(HudFormat.Count(1234567), Is.EqualTo("1234567"));
                Assert.That(HudFormat.OutOf(22), Is.EqualTo("/ 22"));
                Assert.That(HudFormat.GoalRemaining(6, 22), Is.EqualTo("16 to go"));
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = previous;
            }
        }

        [TestCase(0, 22, 0f)]
        [TestCase(11, 22, 0.5f)]
        [TestCase(21, 22, 21f / 22f)]
        [TestCase(22, 22, 1f)]
        [TestCase(30, 22, 1f)]
        [TestCase(1, 1, 1f)]
        public void GoalFill_IsTheClampedFraction(int progress, int target, float expected)
        {
            Assert.That(HudFormat.GoalFill(progress, target), Is.EqualTo(expected));
        }

        [TestCase(TileType.Red, "RED")]
        [TestCase(TileType.Green, "GREEN")]
        [TestCase(TileType.Blue, "BLUE")]
        [TestCase(TileType.Yellow, "YELLOW")]
        [TestCase(TileType.Purple, "PURPLE")]
        [TestCase(TileType.Orange, "ORANGE")]
        public void GoalColorName_UsesTheApprovedLabel(TileType goal, string expected)
        {
            Assert.That(HudFormat.GoalColorName(goal), Is.EqualTo(expected));
        }

        [TestCase(TileType.Empty)]
        [TestCase(TileType.HorizontalRocket)]
        [TestCase(TileType.VerticalRocket)]
        [TestCase(TileType.Propeller)]
        [TestCase(TileType.TNT)]
        [TestCase(TileType.LightBall)]
        [TestCase((TileType)99)]
        public void GoalColorName_RejectsNonGoalTiles(TileType goal)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => HudFormat.GoalColorName(goal));
        }

        [TestCase(TileType.Red, "COLLECT · <color=#F4F6FF>RED</color>")]
        [TestCase(TileType.Yellow, "COLLECT · <color=#F4F6FF>YELLOW</color>")]
        public void CollectGoalLabel_ColorsOnlyTheGoalWord(TileType goal, string expected)
        {
            Assert.That(HudFormat.CollectGoalLabel(goal), Is.EqualTo(expected));
        }

        [TestCase(0, 22, "22 to go")]
        [TestCase(6, 22, "16 to go")]
        [TestCase(21, 22, "1 to go")]
        [TestCase(22, 22, "Goal complete!")]
        [TestCase(30, 22, "Goal complete!")]
        public void GoalRemaining_DisplaysCountUntilComplete(int progress, int target, string expected)
        {
            Assert.That(HudFormat.GoalRemaining(progress, target), Is.EqualTo(expected));
        }

        [TestCase(0, 0)]
        [TestCase(0, -1)]
        [TestCase(-1, 22)]
        public void GoalRemaining_RejectsInvalidProgressOrTarget(int progress, int target)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => HudFormat.GoalRemaining(progress, target));
        }

        [Test]
        public void InvalidValues_Throw()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => HudFormat.Count(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => HudFormat.OutOf(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => HudFormat.OutOf(-3));
            Assert.Throws<ArgumentOutOfRangeException>(() => HudFormat.GoalFill(1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => HudFormat.GoalFill(-1, 22));
        }
    }
}

using System;
using System.Globalization;
using Match3.Core;

namespace Match3.Presentation
{
    // The HUD's text and fill values. Pure formatting, so the views only assign what these return.
    //
    // Every number uses the invariant culture: the HUD shows plain digits on every device language,
    // and a test can compare exact strings. Counts are never negative (LevelProgress guarantees it), so a
    // negative value is a caller bug and fails loudly instead of showing a minus sign.
    public static class HudFormat
    {
        // Moves, score, goal count and the level number: digits only, no grouping separators.
        public static string Count(int value)
        {
            if (value < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "HUD counts cannot be negative.");
            }

            return value.ToString(CultureInfo.InvariantCulture);
        }

        // The smaller total beside a value, such as the "/ 6" in "Level 2 / 6" or the "/ 22" beside a goal count.
        public static string OutOf(int total)
        {
            if (total <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(total), total, "A HUD total must be positive.");
            }

            return "/ " + Count(total);
        }

        // How full the goal track is, from 0 to 1. Clamped, so a count past the target never overdraws the bar.
        public static float GoalFill(int progress, int target)
        {
            ValidateGoal(progress, target);
            return progress >= target ? 1f : (float)progress / target;
        }

        public static string GoalColorName(TileType goalTileType)
        {
            return goalTileType switch
            {
                TileType.Red => "RED",
                TileType.Green => "GREEN",
                TileType.Blue => "BLUE",
                TileType.Yellow => "YELLOW",
                TileType.Purple => "PURPLE",
                TileType.Orange => "ORANGE",
                _ => throw new ArgumentOutOfRangeException(nameof(goalTileType), goalTileType,
                    "A HUD goal must be a normal collectible color."),
            };
        }

        public static string GoalRemaining(int progress, int target)
        {
            ValidateGoal(progress, target);
            return progress >= target ? "Goal complete!" : Count(target - progress) + " to go";
        }

        public static string CollectGoalLabel(TileType goalTileType)
        {
            return "COLLECT · <color=#F4F6FF>" + GoalColorName(goalTileType) + "</color>";
        }

        private static void ValidateGoal(int progress, int target)
        {
            if (target <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(target), target, "The goal target must be positive.");
            }
            if (progress < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(progress), progress, "Goal progress cannot be negative.");
            }
        }
    }
}

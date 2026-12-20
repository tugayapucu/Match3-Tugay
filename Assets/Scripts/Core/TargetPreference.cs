using System;

namespace Match3.Core
{
    // The outstanding collection goal a Propeller's remote flight prefers. Passive data: SpecialEffects decides.
    public readonly struct TargetPreference
    {
        public TileType Color { get; }
        // Goal tiles still needed when the move starts; always at least one.
        public int Remaining { get; }

        public TargetPreference(TileType color, int remaining)
        {
            if (!TileRules.IsNormalMatchItem(color))
            {
                throw new ArgumentException("The preferred target must be a normal color.", nameof(color));
            }

            if (remaining <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(remaining), remaining, "An outstanding goal needs at least one more tile.");
            }

            Color = color;
            Remaining = remaining;
        }
    }
}

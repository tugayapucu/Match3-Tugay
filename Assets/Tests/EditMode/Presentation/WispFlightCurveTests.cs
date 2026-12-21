using NUnit.Framework;
using UnityEngine;

namespace Match3.Presentation.Tests
{
    // Phase 18.6.2: a Wisp's curved flight bends towards the board and never leaves the area of its cell centres, so the
    // copy stays on screen even on the longest edge flights, while still starting and ending exactly on Core's cells.
    public class WispFlightCurveTests
    {
        // The 8 x 8 reference board: cell centres from -3.5 to 3.5 (the 1080 x 1920 camera shows +/-4.5 across).
        private static readonly Vector3 Min = new Vector3(-3.5f, -3.5f, 0f);
        private static readonly Vector3 Max = new Vector3(3.5f, 3.5f, 0f);

        [TestCase(-3.5f, -3.5f, -3.5f, 3.5f, true, TestName = "LeftColumn_Upwards")]
        [TestCase(-3.5f, 3.5f, -3.5f, -3.5f, true, TestName = "LeftColumn_Downwards")]
        [TestCase(3.5f, -3.5f, 3.5f, 3.5f, true, TestName = "RightColumn_Upwards")]
        [TestCase(3.5f, 3.5f, 3.5f, -3.5f, true, TestName = "RightColumn_Downwards")]
        [TestCase(-3.5f, 3.5f, 3.5f, 3.5f, true, TestName = "TopRow_Rightwards")]
        [TestCase(3.5f, 3.5f, -3.5f, 3.5f, true, TestName = "TopRow_Leftwards")]
        [TestCase(-3.5f, -3.5f, 3.5f, -3.5f, true, TestName = "BottomRow_Rightwards")]
        [TestCase(3.5f, -3.5f, -3.5f, -3.5f, true, TestName = "BottomRow_Leftwards")]
        [TestCase(-3.5f, -3.5f, 3.5f, 3.5f, false, TestName = "Diagonal_CornerToCorner")]
        [TestCase(3.5f, -3.5f, -3.5f, 3.5f, false, TestName = "Diagonal_OtherCorners")]
        public void LongFlight_StaysWithinTheCellCentres_AndEndsExactlyOnItsCells(float sx, float sy, float ex, float ey,
            bool alongAnEdge)
        {
            var start = new Vector3(sx, sy, 0f);
            var end = new Vector3(ex, ey, 0f);
            Vector3 control = SpecialEffectVisuals.FlightControlPoint(start, end, Min, Max);

            float farthestFromLine = 0f;
            Vector3 along = (end - start).normalized;
            for (int i = 0; i <= 200; i++)
            {
                Vector3 p = SpecialEffectVisuals.Bezier(start, control, end, i / 200f);
                Assert.That(p.x, Is.InRange(Min.x - 1e-4f, Max.x + 1e-4f), "x at t=" + i / 200f);
                Assert.That(p.y, Is.InRange(Min.y - 1e-4f, Max.y + 1e-4f), "y at t=" + i / 200f);
                farthestFromLine = Mathf.Max(farthestFromLine, Vector3.Cross(along, p - start).magnitude);
            }

            Assert.That(Vector3.Distance(SpecialEffectVisuals.Bezier(start, control, end, 0f), start), Is.LessThan(1e-5f));
            Assert.That(Vector3.Distance(SpecialEffectVisuals.Bezier(start, control, end, 1f), end), Is.LessThan(1e-5f));
            if (alongAnEdge)
            {
                // The bend turns inwards, over the board, and keeps its full size (0.15 of the seven-cell distance).
                Assert.That(farthestFromLine, Is.EqualTo(1.05f).Within(0.01f), "An edge flight still curves visibly.");
            }
        }

        // A flight that already bends towards the board and stays inside keeps the original curve.
        [Test]
        public void InteriorFlight_BendingTowardsTheCentre_KeepsTheOriginalCurve()
        {
            var start = new Vector3(-1.5f, -2.5f, 0f);
            var end = new Vector3(1.5f, -2.5f, 0f);
            Vector3 original = (start + end) * 0.5f + new Vector3(0f, 3f, 0f) * 0.3f;

            Assert.That(Vector3.Distance(SpecialEffectVisuals.FlightControlPoint(start, end, Min, Max), original),
                Is.LessThan(1e-5f));
        }
    }
}

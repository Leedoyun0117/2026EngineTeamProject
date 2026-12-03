using LDY.Hud.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public class CueBubbleRulesTests {
        // 폭 4, 높이 1 막대를 중심(0,0)에 두고 각도별로 돌린 모서리 좌표.
        private static float[] Bar(double degrees) {
            var rad = degrees * System.Math.PI / 180.0;
            var c = (float)System.Math.Cos(rad);
            var s = (float)System.Math.Sin(rad);
            var corners = new[] { (-2f, -0.5f), (2f, -0.5f), (-2f, 0.5f), (2f, 0.5f) };
            var xy = new float[8];
            for (var i = 0; i < 4; i++) {
                xy[i * 2] = corners[i].Item1 * c - corners[i].Item2 * s;
                xy[i * 2 + 1] = corners[i].Item1 * s + corners[i].Item2 * c;
            }

            return xy;
        }

        [Test]
        public void MaxReach_DoesNotChangeWithRotation() {
            var expected = (float)System.Math.Sqrt(2 * 2 + 0.5 * 0.5);
            for (var degrees = 0; degrees < 360; degrees += 17)
                Assert.That(CueBubbleRules.MaxReach(0f, 0f, Bar(degrees)), Is.EqualTo(expected).Within(1e-4f));
        }

        [Test]
        public void MaxReach_OffCenterPivot_UsesFarthestCorner() {
            var xy = new[] { 0f, 0f, 4f, 0f, 0f, 1f, 4f, 1f };
            Assert.That(CueBubbleRules.MaxReach(0f, 0f, xy), Is.EqualTo((float)System.Math.Sqrt(17)).Within(1e-4f));
        }

        [Test]
        public void MaxReach_Empty_IsZero() {
            Assert.That(CueBubbleRules.MaxReach(1f, 1f, null), Is.EqualTo(0f));
            Assert.That(CueBubbleRules.MaxReach(1f, 1f, new float[0]), Is.EqualTo(0f));
        }

        [Test]
        public void AnchorAbovePivot_CentersOnPivotAndTopsAtReach() {
            var anchor = CueBubbleRules.AnchorAbovePivot(new HudRect(10f, 3f, 5f, 1f), 3f, 7f, 2.5f);
            Assert.That(anchor.CenterX, Is.EqualTo(3f).Within(1e-5f));
            Assert.That(anchor.Top, Is.EqualTo(9.5f).Within(1e-5f));
            Assert.That(anchor.Width, Is.EqualTo(5f).Within(1e-5f));
        }

        [Test]
        public void AnchorAbovePivot_NegativeReach_ClampsToPivot() {
            Assert.That(CueBubbleRules.AnchorAbovePivot(new HudRect(0f, 0f, 1f, 1f), 0f, 4f, -3f).Top,
                Is.EqualTo(4f).Within(1e-5f));
        }

        [Test]
        public void RaiseTop_OnlyMovesTop() {
            var raised = CueBubbleRules.RaiseTop(new HudRect(1f, 2f, 3f, 4f), 0.5f);
            Assert.That(raised.Y, Is.EqualTo(2f));
            Assert.That(raised.Top, Is.EqualTo(6.5f).Within(1e-5f));
            Assert.That(CueBubbleRules.RaiseTop(new HudRect(1f, 2f, 3f, 4f), -1f).Top, Is.EqualTo(6f));
        }

        [Test]
        public void RingClearance_OnlyWhenStopped_AndLargerWhenRotating() {
            Assert.That(CueBubbleRules.RingClearance(false, 4, 100f, false), Is.EqualTo(0f));
            Assert.That(CueBubbleRules.RingClearance(true, 4, 100f, false), Is.EqualTo(0.04f).Within(1e-6f));
            Assert.That(CueBubbleRules.RingClearance(true, 4, 100f, true), Is.GreaterThan(0.04f));
            Assert.That(CueBubbleRules.RingClearance(true, 4, 0f, false), Is.EqualTo(0f));
        }

        [Test]
        public void IconBrightness_DimmedOnlyWhenStopped() {
            Assert.That(CueBubbleRules.IconBrightness(false), Is.EqualTo(1f));
            Assert.That(CueBubbleRules.IconBrightness(true), Is.LessThan(1f));
        }
    }

    public class StopTintRulesTests {
        [Test]
        public void Alpha_IsClampedBelowOpaque() {
            Assert.That(StopTintRules.Alpha(1f), Is.EqualTo(StopTintRules.MaxAlpha));
            Assert.That(StopTintRules.Alpha(-1f), Is.EqualTo(0f));
            Assert.That(StopTintRules.Alpha(0.3f), Is.EqualTo(0.3f));
            Assert.That(StopTintRules.Alpha(float.NaN), Is.EqualTo(StopTintRules.DefaultAlpha));
        }

        [Test]
        public void MaxAlpha_NeverCoversTheSprite_AndDefaultIsInPlannedRange() {
            Assert.That(StopTintRules.MaxAlpha, Is.LessThan(0.7f));
            Assert.That(StopTintRules.DefaultAlpha, Is.InRange(0.25f, 0.35f));
        }
    }
}

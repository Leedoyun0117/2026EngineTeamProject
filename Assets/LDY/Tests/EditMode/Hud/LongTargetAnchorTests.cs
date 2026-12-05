using LDY.Hud.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public class LongTargetAnchorTests {
        // 화면: x 0~20, y 0~10.
        private static readonly HudRect View = new HudRect(0f, 0f, 20f, 10f);

        [Test]
        public void IsLong_OverFortyPercentOfViewWidth() {
            Assert.That(LongTargetAnchor.IsLong(new HudRect(0f, 0f, 8.1f, 1f), View), Is.True);
            Assert.That(LongTargetAnchor.IsLong(new HudRect(0f, 0f, 8f, 1f), View), Is.False);
            Assert.That(LongTargetAnchor.IsLong(new HudRect(0f, 0f, 1f, 1f), View), Is.False);
        }

        [Test]
        public void WiderThanView_AnchorIsInsideRightEdgeOfView() {
            var wall = new HudRect(-30f, 9f, 80f, 2f); // 화면 양옆·위로 넘친 벽
            Assert.That(LongTargetAnchor.TryOverlap(wall, View, out var overlap), Is.True);
            Assert.That(LongTargetAnchor.RightInsideX(overlap, LongTargetAnchor.Inset), Is.EqualTo(18.5f).Within(1e-4f));
        }

        [Test]
        public void RightEndOnScreen_AnchorIsInsideRightEndOfTarget() {
            var wall = new HudRect(-30f, 5f, 42f, 1f); // 오른쪽 끝 x=12가 화면 안
            Assert.That(LongTargetAnchor.TryOverlap(wall, View, out var overlap), Is.True);
            Assert.That(LongTargetAnchor.RightInsideX(overlap, LongTargetAnchor.Inset), Is.EqualTo(10.5f).Within(1e-4f));
        }

        [Test]
        public void NarrowOverlap_DoesNotPassCenter() {
            var overlap = new HudRect(19f, 0f, 1f, 1f);
            Assert.That(LongTargetAnchor.RightInsideX(overlap, LongTargetAnchor.Inset), Is.EqualTo(19.5f).Within(1e-4f));
        }

        [Test]
        public void OffScreenTarget_HasNoOverlap() {
            Assert.That(LongTargetAnchor.TryOverlap(new HudRect(25f, 0f, 40f, 1f), View, out _), Is.False);
            Assert.That(LongTargetAnchor.TryOverlap(new HudRect(0f, 12f, 40f, 1f), View, out _), Is.False);
        }

        [Test]
        public void ClampBottom_KeepsIconInsideVerticalMargins() {
            Assert.That(LongTargetAnchor.ClampBottom(11f, 0.2f, View, 1f), Is.EqualTo(8.8f).Within(1e-4f));
            Assert.That(LongTargetAnchor.ClampBottom(-3f, 0.2f, View, 1f), Is.EqualTo(1f).Within(1e-4f));
            Assert.That(LongTargetAnchor.ClampBottom(4f, 0.2f, View, 1f), Is.EqualTo(4f).Within(1e-4f));
        }

        [Test]
        public void Follow_MovesPartWayWithoutOvershoot() {
            var next = LongTargetAnchor.Follow(0f, 10f, 1f / 60f, LongTargetAnchor.FollowRate);
            Assert.That(next, Is.GreaterThan(0f).And.LessThan(10f));
            Assert.That(LongTargetAnchor.Follow(0f, 10f, 0f, LongTargetAnchor.FollowRate), Is.EqualTo(0f));
            Assert.That(LongTargetAnchor.Follow(0f, 10f, 10f, LongTargetAnchor.FollowRate), Is.EqualTo(10f).Within(1e-3f));
        }
    }
}

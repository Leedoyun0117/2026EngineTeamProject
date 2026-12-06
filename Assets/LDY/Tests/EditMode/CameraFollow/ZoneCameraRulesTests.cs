using LDY.CameraFollow.Core;
using NUnit.Framework;

namespace LDY.Tests.CameraFollow {
    public class ZoneCameraRulesTests {
        [Test]
        public void ZoomedSizeIsLargerThanBaseByTheFactor() {
            Assert.AreEqual(6.25f, ZoneCameraRules.ZoomedSize(5f), 1e-4f);
            Assert.Greater(ZoneCameraRules.ZoomOutFactor, 1f);
            Assert.AreEqual(0.6f, ZoneCameraRules.TransitionSeconds, 1e-4f);
        }

        [Test]
        public void InsideUsesTheBoxIncludingEdges() {
            Assert.IsTrue(ZoneCameraRules.Inside(55f, 3f, 55f, 0f, 70f, 20f));
            Assert.IsTrue(ZoneCameraRules.Inside(70f, 3f, 55f, 0f, 70f, 20f));
            Assert.IsFalse(ZoneCameraRules.Inside(54.9f, 3f, 55f, 0f, 70f, 20f));
            Assert.IsFalse(ZoneCameraRules.Inside(70.1f, 3f, 55f, 0f, 70f, 20f));
        }

        [Test]
        public void WeightRisesToOneOverTheTransitionTime() {
            var w = 0f;
            for (var i = 0; i < 30; i++)
                w = ZoneCameraRules.Weight(w, true, 0.02f, 0.6f);

            Assert.AreEqual(1f, w, 1e-4f);
        }

        [Test]
        public void WeightIsHalfwayAfterHalfTheTime() {
            var w = 0f;
            for (var i = 0; i < 15; i++)
                w = ZoneCameraRules.Weight(w, true, 0.02f, 0.6f);

            Assert.AreEqual(0.5f, w, 1e-3f);
            Assert.AreEqual(0.5f, ZoneCameraRules.Eased(w), 1e-3f);
        }

        [Test]
        public void LeavingReturnsToZeroAndStaysThere() {
            var w = 1f;
            for (var i = 0; i < 100; i++)
                w = ZoneCameraRules.Weight(w, false, 0.02f, 0.6f);

            Assert.AreEqual(0f, w, 1e-6f);
        }

        [Test]
        public void ZeroDurationSwitchesAtOnce() {
            Assert.AreEqual(1f, ZoneCameraRules.Weight(0f, true, 0.02f, 0f));
            Assert.AreEqual(0f, ZoneCameraRules.Weight(1f, false, 0.02f, 0f));
        }

        [Test]
        public void SizeInterpolatesBetweenFiveAndFourPointTwo() {
            Assert.AreEqual(5f, ZoneCameraRules.OrthoSize(5f, 4.2f, 0f), 1e-5f);
            Assert.AreEqual(4.6f, ZoneCameraRules.OrthoSize(5f, 4.2f, 0.5f), 1e-5f);
            Assert.AreEqual(4.2f, ZoneCameraRules.OrthoSize(5f, 4.2f, 1f), 1e-5f);
        }

        [Test]
        public void CenterMovesToTheZoneHeightWhenFullyIn() {
            Assert.AreEqual(5.6f, ZoneCameraRules.CenterY(5f, 5.6f, 1f, 2.3f, 4.2f, 0.5f), 1e-5f);
            Assert.AreEqual(5f, ZoneCameraRules.CenterY(5f, 5.6f, 0f, 2.3f, 4.2f, 0.5f), 1e-5f);
            Assert.AreEqual(5.3f, ZoneCameraRules.CenterY(5f, 5.6f, 0.5f, 2.3f, 4.2f, 0.5f), 1e-5f);
        }

        [Test]
        public void PlayerNeverLeavesTheScreenMargins() {
            // 플레이어가 높이 점프해 y 12: 중심 5.6이면 화면 위(9.8)를 넘으므로 중심이 따라 올라간다
            var y = ZoneCameraRules.CenterY(5f, 5.6f, 1f, 12f, 4.2f, 0.5f);
            Assert.GreaterOrEqual(y + 4.2f - 0.5f, 12f - 1e-4f);
        }

        [Test]
        public void ZoomedViewShowsFloorAndSpiderBody() {
            // 확대 중(크기 4.2, 중심 5.6): 바닥 윗면 y 2와 거미 몸 윗부분 y 9.525가 모두 보인다
            var bottom = ZoneCameraRules.VisibleBottom(5.6f, 4.2f);
            var top = ZoneCameraRules.VisibleTop(5.6f, 4.2f);
            Assert.AreEqual(1.4f, bottom, 1e-4f);
            Assert.AreEqual(9.8f, top, 1e-4f);
            Assert.Less(bottom, 2f);
            Assert.Greater(top, 9.525f);
        }
    }
}

namespace LDY.Tests.CameraFollow {
    // 거미 구역은 축소(직교 5 → 6, 중심 y 6.5)다. 화면이 맵 경계(x 0~80, y 0~20) 안에 있는지와 playerMargin을 확인한다.
    public class ZoneCameraZoomOutTests {
        private const float BaseSize = 5f;
        private const float ZoomSize = 6f;
        private const float CenterY = 6.5f;
        private const float Aspect = 16f / 9f;

        [Test]
        public void SizeGrowsFromFiveToSix() {
            Assert.AreEqual(5f, ZoneCameraRules.OrthoSize(BaseSize, ZoomSize, 0f), 1e-5f);
            Assert.AreEqual(5.5f, ZoneCameraRules.OrthoSize(BaseSize, ZoomSize, 0.5f), 1e-5f);
            Assert.AreEqual(6f, ZoneCameraRules.OrthoSize(BaseSize, ZoomSize, 1f), 1e-5f);
        }

        [Test]
        public void VisibleYIsHalfToTwelveAndHalfInsideTheConfiner() {
            Assert.AreEqual(0.5f, ZoneCameraRules.VisibleBottom(CenterY, ZoomSize), 1e-5f);
            Assert.AreEqual(12.5f, ZoneCameraRules.VisibleTop(CenterY, ZoomSize), 1e-5f);

            // Confiner 경계 y 0~20에서 허용되는 카메라 중심 범위에 6.5가 들어간다.
            var range = AxisRange.ForCenter(0f, 20f, ZoomSize);
            Assert.AreEqual(6f, range.Min, 1e-5f);
            Assert.AreEqual(14f, range.Max, 1e-5f);
            Assert.AreEqual(CenterY, range.Clamp(CenterY), 1e-5f);
        }

        [Test]
        public void ZoomedOutViewNeverPassesTheMapRightEdge() {
            var halfWidth = ZoomSize * Aspect;
            var range = AxisRange.ForCenter(0f, 80f, halfWidth);

            // 구역 오른쪽 끝(x 70)에 선 플레이어를 따라가도 카메라 중심은 69.33까지라 화면 오른쪽 끝은 80 이하다.
            Assert.LessOrEqual(range.Clamp(70f) + halfWidth, 80f + 1e-4f);
            Assert.LessOrEqual(range.Clamp(80f) + halfWidth, 80f + 1e-4f);
            Assert.GreaterOrEqual(range.Clamp(0f) - halfWidth, -1e-4f);
        }

        [Test]
        public void FloorStaysVisibleWhileZoomedOut() {
            Assert.Less(ZoneCameraRules.VisibleBottom(CenterY, ZoomSize), 2f);
        }

        [Test]
        public void CenterReachesTheZoneHeightWhenFullyIn() {
            Assert.AreEqual(CenterY, ZoneCameraRules.CenterY(5f, CenterY, 1f, 2.3f, ZoomSize, 0.5f), 1e-5f);
        }

        [Test]
        public void MarginKeepsThePlayerInsideTheZoomedOutScreen() {
            const float margin = 0.5f;
            // 높이 점프한 플레이어(y 14): 중심이 따라 올라가 화면 아래 가장자리에서 margin 안쪽에 있다.
            var high = ZoneCameraRules.CenterY(5f, CenterY, 1f, 14f, ZoomSize, margin);
            Assert.GreaterOrEqual(14f, ZoneCameraRules.VisibleBottom(high, ZoomSize) + margin - 1e-4f);
            // 바닥에 선 플레이어(y 2.3)는 화면 아래 가장자리(0.5)보다 margin 이상 위에 있다.
            var low = ZoneCameraRules.CenterY(5f, CenterY, 1f, 2.3f, ZoomSize, margin);
            Assert.GreaterOrEqual(2.3f, ZoneCameraRules.VisibleBottom(low, ZoomSize) + margin - 1e-4f);
            Assert.LessOrEqual(2.3f, ZoneCameraRules.VisibleTop(low, ZoomSize) - margin + 1e-4f);
        }

        [Test]
        public void MarginAlsoHoldsWhileThePlayerIsFarBelowTheZoneCenter() {
            // 반높이가 커져(6) 허용 폭이 5.5로 늘어도, 플레이어가 아래로 5.5를 넘게 벗어나면 중심이 따라 내려온다.
            var y = ZoneCameraRules.CenterY(5f, CenterY, 1f, 0.5f, ZoomSize, 0.5f);
            Assert.LessOrEqual(y, 0.5f + 5.5f + 1e-4f);
        }
    }
}

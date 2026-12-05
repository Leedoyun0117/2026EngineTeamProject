using LDY.Piston;
using NUnit.Framework;

namespace LDY.Tests {
    public sealed class PistonScaleTests {
        [Test]
        public void FactorIsCurrentOverBase() {
            Assert.AreEqual(0.5f, PistonScale.Factor(0.5f, 1f), 1e-6f);
            Assert.AreEqual(1.5f, PistonScale.Factor(3f, 2f), 1e-6f);
            Assert.AreEqual(1f, PistonScale.Factor(2f, 0f), 1e-6f);
        }

        [Test]
        public void ShrinkingKeepsEverythingInsideOriginalSweptRange() {
            // 마운트 u=8, 기둥 0, 머리 3, 찍는 거리 1: 가장 먼 곳은 마운트에서 4칸
            Assert.AreEqual(4f, PistonScale.Reach(0f, 3f, 1f, 1f), 1e-6f);
            Assert.AreEqual(2f, PistonScale.Reach(0f, 3f, 1f, 0.5f), 1e-6f);
            Assert.AreEqual(6f, PistonScale.Reach(0f, 3f, 1f, 1.5f), 1e-6f);
        }

        [Test]
        public void RestBaseScalesAboutMount() {
            // 기둥 5칸 피스톤: 마운트 23, 크기 0.5면 고정변은 마운트에서 2.5칸, 1.5면 7.5칸
            Assert.AreEqual(18f, PistonScale.RestBase(23f, 5f, 1f), 1e-5f);
            Assert.AreEqual(20.5f, PistonScale.RestBase(23f, 5f, 0.5f), 1e-5f);
            Assert.AreEqual(15.5f, PistonScale.RestBase(23f, 5f, 1.5f), 1e-5f);
        }

        [Test]
        public void ZeroRodKeepsFixedEdgeAtMountForAnyScale() {
            foreach (var s in new[] { 0.5f, 1f, 1.5f })
                Assert.AreEqual(16f, PistonScale.RestBase(16f, 0f, s), 1e-5f);
        }

        [Test]
        public void StrokeAndEndScaleTogether() {
            Assert.AreEqual(1f, PistonScale.Stroke(2f, 0.5f), 1e-6f);
            Assert.AreEqual(14f, PistonScale.EndBase(16f, 0f, 2f, 1f), 1e-6f);
            Assert.AreEqual(15f, PistonScale.EndBase(16f, 0f, 2f, 0.5f), 1e-6f);
            Assert.AreEqual(0f, PistonScale.Stroke(-1f, 2f), 1e-6f);
        }

        [Test]
        public void SmallerPistonStopsShortOfBulletBand() {
            // 2-2 (93,5) 보정 뒤: 마운트 9, 머리 3, 거리 1 → 기본 크기는 y 5~9 구간(길 6.1~7.1을 덮음), 0.5배는 마운트에서 2칸 = y 7~9 구간(길 밖)
            var bandMin = 6.1f;
            Assert.Less(9f - PistonScale.Reach(0f, 3f, 1f, 1f), bandMin);
            Assert.Greater(9f - PistonScale.Reach(0f, 3f, 1f, 0.5f), bandMin + 0.8f);
        }

        [Test]
        public void GrowthNeedsRoom() {
            Assert.IsTrue(PistonScale.Fits(4f, 4f));
            Assert.IsTrue(PistonScale.Fits(4.04f, 4f));
            Assert.IsFalse(PistonScale.Fits(6f, 4f));
            Assert.IsFalse(PistonScale.FitsWidth(3f, 1.5f, 1f, 5f), "한쪽 벽이 1칸이면 폭 4.5(반쪽 2.25)는 못 들어간다");
            Assert.IsTrue(PistonScale.FitsWidth(3f, 1.5f, 3f, 3f));
        }
    }

    public sealed class PistonStartFixTests {
        [Test]
        public void StuckHeadFoldsIntoCeilingTileAndGainsStroke() {
            // 2-2 (93,5): 마운트 5.03에 떠 있고 머리 y 2.03~5.03, 바닥 y 2.0, 천장 아랫면 8, 타일 두께 1, 기둥 때문에 찍는 면은 5
            var plan = PistonStartFix.Plan(5.03f, 5.03f, 3f, 2f, 8f, 1f);
            Assert.IsTrue(plan.Needed);
            Assert.AreEqual(0.03f, plan.StrokeBefore, 1e-4f);
        }

        [Test]
        public void PillarBelowGivesOneCellStroke() {
            var plan = PistonStartFix.Plan(5.03f, 5.03f, 3f, 5f, 8f, 1f);
            Assert.IsTrue(plan.Needed);
            Assert.IsTrue(plan.Possible);
            Assert.AreEqual(9f, plan.Mount, 1e-5f);
            Assert.AreEqual(9f, plan.RestBase, 1e-5f);
            Assert.AreEqual(1f, plan.Raise, 1e-5f);
            Assert.AreEqual(1f, plan.StrokeAfter, 1e-4f);
        }

        [Test]
        public void HealthyPistonIsLeftAlone() {
            // (37,13): 마운트 16 = 천장 아랫면 16, 머리 13~16, 바닥 윗면 11
            var plan = PistonStartFix.Plan(16f, 16f, 3f, 11f, 16f, 4f);
            Assert.IsFalse(plan.Needed);
            Assert.AreEqual(2f, plan.StrokeBefore, 1e-5f);
        }

        [Test]
        public void RodPistonAttachedToCeilingIsNotDetached() {
            // (87,13): 마운트 23 = 천장 면, 기둥 5, 머리 13~18, 바닥 윗면 9
            var plan = PistonStartFix.Plan(23f, 18f, 5f, 9f, 23f, 1f);
            Assert.IsFalse(plan.Needed);
        }

        [Test]
        public void NoRetractRoomMeansImpossible() {
            var plan = PistonStartFix.Plan(5f, 5f, 3f, 5f, 8f, 0f);
            Assert.IsTrue(plan.Needed);
            Assert.IsFalse(plan.Possible);
        }

        [Test]
        public void RodLengthIsKeptWhenFolding() {
            var plan = PistonStartFix.Plan(5f, 3f, 1f, 1f, 8f, 1f);   // 기둥 2칸
            Assert.AreEqual(9f, plan.Mount, 1e-5f);
            Assert.AreEqual(7f, plan.RestBase, 1e-5f);
        }
    }
}

using LDY.Hive.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public class TrapContactRuleTests {
        private const float TrapTop = 2.66f;
        private const float Tolerance = 0.05f;

        [Test]
        public void HiveStillHighAboveTrapDoesNotBreak() {
            // 곰덫 위 3~4칸 공중에서는 부서지지 않는다.
            Assert.IsFalse(TrapContactRule.BottomReachesTop(TrapTop + 3.5f, TrapTop, Tolerance));
            Assert.IsFalse(TrapContactRule.BottomReachesTop(TrapTop + 0.5f, TrapTop, Tolerance));
        }

        [Test]
        public void BottomTouchingTrapTopBreaks() {
            Assert.IsTrue(TrapContactRule.BottomReachesTop(TrapTop, TrapTop, Tolerance));
            Assert.IsTrue(TrapContactRule.BottomReachesTop(TrapTop + 0.04f, TrapTop, Tolerance));
            Assert.IsTrue(TrapContactRule.BottomReachesTop(TrapTop - 0.2f, TrapTop, Tolerance));
        }

        [Test]
        public void SunkenHiveIsLiftedToTheTrapTop() {
            Assert.AreEqual(0.2f, TrapContactRule.LiftToTop(TrapTop - 0.2f, TrapTop), 1e-4f);
            Assert.AreEqual(0f, TrapContactRule.LiftToTop(TrapTop + 0.03f, TrapTop), 1e-4f);
        }
    }

    public class GroundCastRuleTests {
        [Test]
        public void CastDistanceIsOneTickOfTravelPlusMargin() {
            Assert.AreEqual(0.3f + 0.05f, GroundCastRule.CastDistance(-15f, 0.02f, 0.05f), 1e-4f);
            Assert.AreEqual(0.05f, GroundCastRule.CastDistance(0f, 0.02f, 0.05f), 1e-4f);
        }

        [Test]
        public void GroundFarBelowIsNotALanding() {
            // 아래 끝이 바닥에서 3칸 위: 이번 틱 이동량 안에서 바닥이 안 잡힌다
            var distance = GroundCastRule.CastDistance(-15f, 0.02f, 0.05f);
            Assert.IsFalse(GroundCastRule.Lands(true, 3f, distance));
            Assert.IsFalse(GroundCastRule.Lands(false, 0f, distance));
        }

        [Test]
        public void GroundWithinTheTickLandsEvenWhenSlightlyBuried() {
            var distance = GroundCastRule.CastDistance(-15f, 0.02f, 0.05f);
            Assert.IsTrue(GroundCastRule.Lands(true, 0.3f, distance));
            Assert.IsTrue(GroundCastRule.Lands(true, -0.1f, distance));
        }

        [Test]
        public void LandingMovesTheBottomOntoTheSurface() {
            Assert.AreEqual(0.25f, GroundCastRule.DropToGround(2.25f, 2f), 1e-4f);
            Assert.AreEqual(-0.1f, GroundCastRule.DropToGround(1.9f, 2f), 1e-4f);
        }
    }

    public class BreakCleanupTests {
        [Test]
        public void VanishesOnlyAfterAnimationPlusLinger() {
            // 프레임 3개, 10fps → 0.3초 + 여유 0.3초
            Assert.AreEqual(0.3f, BreakCleanup.AnimationSeconds(3, 10f), 1e-4f);
            Assert.IsFalse(BreakCleanup.IsDone(0.5f, 3, 10f, 0.3f));
            Assert.IsTrue(BreakCleanup.IsDone(0.6f, 3, 10f, 0.3f));
            Assert.IsTrue(BreakCleanup.IsDone(2f, 3, 10f, 0.3f));
        }

        [Test]
        public void NoFramesMeansOnlyTheLingerRemains() {
            Assert.IsFalse(BreakCleanup.IsDone(0.2f, 0, 10f, 0.3f));
            Assert.IsTrue(BreakCleanup.IsDone(0.3f, 0, 10f, 0.3f));
        }
    }
}

namespace LDY.Tests {
    using LDY.TrapSpawn.Core;

    public class TrapSpawnRefusalTests {
        [Test]
        public void ArmedTrapInsideRadiusBlocks() {
            Assert.IsTrue(SpotRule.Blocks(0f, true, SpotRule.DefaultRadius));
            Assert.IsTrue(SpotRule.Blocks(0.3f, true, SpotRule.DefaultRadius));
        }

        [Test]
        public void SnappedTrapDoesNotBlock() {
            Assert.IsFalse(SpotRule.Blocks(0f, false, SpotRule.DefaultRadius));
        }

        [Test]
        public void DraggedAwayTrapDoesNotBlock() {
            Assert.IsFalse(SpotRule.Blocks(0.31f, true, SpotRule.DefaultRadius));
            Assert.IsFalse(SpotRule.Blocks(3f, true, SpotRule.DefaultRadius));
        }

        [Test]
        public void GateRefusesTooSoonThenSpotTakenThenAllows() {
            var gate = new TrapSpawnGate(0.6f);
            Assert.AreEqual(SpawnVerdict.Spawn, gate.Evaluate(1f, false));
            Assert.AreEqual(SpawnVerdict.TooSoon, gate.Evaluate(1.2f, false));
            Assert.AreEqual(SpawnVerdict.SpotTaken, gate.Evaluate(2f, true));
            Assert.AreEqual(SpawnVerdict.Spawn, gate.Evaluate(2.1f, false));
        }
    }
}

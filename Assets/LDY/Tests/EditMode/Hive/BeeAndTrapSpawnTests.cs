using LDY.Hive.Core;
using LDY.TrapSpawn.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public class BeeSteeringTests {
        private static readonly BeeTuning Chase = new BeeTuning(5f, 6f, 0f, 1f, 0f);

        [Test]
        public void BeeApproachesTargetAndStaysBelowMaxSpeed() {
            var bee = new BeeAgent { X = 0f, Y = 0f };
            for (var i = 0; i < 100; i++)
                BeeSteering.Step(ref bee, 10f, 0f, i * 0.02f, Chase, 0.02f);

            Assert.Greater(bee.X, 5f);
            Assert.LessOrEqual(bee.VelocityX, 5.0001f);
            Assert.AreEqual(0f, bee.Y, 0.001f);
        }

        [Test]
        public void WobbleMakesBeeLeaveTheStraightLine() {
            var bee = new BeeAgent { X = 0f, Y = 0f, WobblePhase = 0.25f };
            var wobbly = new BeeTuning(5f, 6f, 3f, 1f, 0f);
            for (var i = 0; i < 50; i++)
                BeeSteering.Step(ref bee, 10f, 0f, i * 0.02f, wobbly, 0.02f);

            Assert.Greater(System.Math.Abs(bee.Y), 0.001f);
        }

        [Test]
        public void ArriveRadiusSlowsBeeNearTarget() {
            var bee = new BeeAgent { X = 0f, Y = 0f };
            var arrive = new BeeTuning(5f, 20f, 0f, 1f, 2f);
            for (var i = 0; i < 400; i++)
                BeeSteering.Step(ref bee, 1f, 0f, i * 0.02f, arrive, 0.02f);

            Assert.AreEqual(1f, bee.X, 0.05f);
            Assert.Less(System.Math.Abs(bee.VelocityX), 0.2f);
        }

        [Test]
        public void ZeroDeltaTimeDoesNotMove() {
            var bee = new BeeAgent { X = 1f, Y = 2f };
            BeeSteering.Step(ref bee, 9f, 9f, 0f, Chase, 0f);
            Assert.AreEqual(1f, bee.X);
            Assert.AreEqual(2f, bee.Y);
        }
    }

    public class TrapSpawnGateTests {
        [Test]
        public void EveryPressSpawnsWhenSpacedOut() {
            var gate = new TrapSpawnGate(0.5f);
            Assert.AreEqual(SpawnVerdict.Spawn, gate.Evaluate(0f, false));
            Assert.AreEqual(SpawnVerdict.Spawn, gate.Evaluate(0.6f, false));
            Assert.AreEqual(SpawnVerdict.Spawn, gate.Evaluate(1.2f, false));
        }

        [Test]
        public void RapidPressesAreBlocked() {
            var gate = new TrapSpawnGate(0.5f);
            Assert.AreEqual(SpawnVerdict.Spawn, gate.Evaluate(0f, false));
            Assert.AreEqual(SpawnVerdict.TooSoon, gate.Evaluate(0.2f, false));
            Assert.AreEqual(SpawnVerdict.TooSoon, gate.Evaluate(0.49f, false));
            Assert.AreEqual(SpawnVerdict.Spawn, gate.Evaluate(0.5f, false));
        }

        [Test]
        public void RefusedPressDoesNotExtendTheInterval() {
            var gate = new TrapSpawnGate(0.5f);
            Assert.AreEqual(SpawnVerdict.Spawn, gate.Evaluate(0f, false));
            Assert.AreEqual(SpawnVerdict.TooSoon, gate.Evaluate(0.4f, false));
            Assert.AreEqual(SpawnVerdict.Spawn, gate.Evaluate(0.55f, false));
        }

        [Test]
        public void OccupiedSpotIsBlockedAndDoesNotStartTheInterval() {
            var gate = new TrapSpawnGate(0.5f);
            Assert.AreEqual(SpawnVerdict.SpotTaken, gate.Evaluate(0f, true));
            Assert.AreEqual(SpawnVerdict.Spawn, gate.Evaluate(0.1f, false));
        }

        [Test]
        public void FirstPressIsNeverTooSoonEvenAtTimeZero() {
            Assert.AreEqual(SpawnVerdict.Spawn, new TrapSpawnGate(10f).Evaluate(0f, false));
        }

        [Test]
        public void UnlimitedCountOverManyPresses() {
            var gate = new TrapSpawnGate(0.1f);
            var spawned = 0;
            for (var i = 0; i < 200; i++)
                if (gate.Evaluate(i * 0.2f, false) == SpawnVerdict.Spawn)
                    spawned++;
            Assert.AreEqual(200, spawned);
        }
    }

    public class PresserSetTests {
        [Test]
        public void OnlyTheFirstColliderIsANewPress() {
            var set = new PresserSet();
            Assert.IsTrue(set.Enter(1));
            Assert.IsFalse(set.Enter(2)); // 같은 플레이어의 다른 콜라이더
            Assert.IsFalse(set.Enter(1)); // 같은 콜라이더 중복
            Assert.IsTrue(set.IsPressed);
        }

        [Test]
        public void ReleasedOnlyWhenLastColliderLeaves() {
            var set = new PresserSet();
            set.Enter(1);
            set.Enter(2);
            Assert.IsFalse(set.Exit(1));
            Assert.IsTrue(set.Exit(2));
            Assert.IsFalse(set.IsPressed);
            Assert.IsFalse(set.Exit(2));
        }

        [Test]
        public void SteppingOffAndOnPressesAgain() {
            var set = new PresserSet();
            Assert.IsTrue(set.Enter(1));
            set.Exit(1);
            Assert.IsTrue(set.Enter(1));
        }
    }
}

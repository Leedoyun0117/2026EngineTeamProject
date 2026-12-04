using LDY.LockSwitch.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public sealed class HorizontalRulesTests {
        [TestCase(0f, true)]
        [TestCase(180f, true)]
        [TestCase(-180f, true)]
        [TestCase(360f, true)]
        [TestCase(2.9f, true)]
        [TestCase(177.5f, true)]
        [TestCase(-2.5f, true)]
        [TestCase(3.1f, false)]
        [TestCase(90f, false)]
        [TestCase(-90f, false)]
        [TestCase(270f, false)]
        [TestCase(45f, false)]
        public void HorizontalWithinThreeDegrees(float angle, bool expected) {
            Assert.AreEqual(expected, HorizontalRules.IsHorizontal(angle, 3f));
        }

        [TestCase(359f, 1f)]
        [TestCase(1f, 359f)]
        [TestCase(10f, 350f)]
        public void GapCrossesFullTurnShort(float a, float b) {
            Assert.Less(HorizontalRules.AngleGap(a, b), 20.1f);
        }

        [Test]
        public void DistanceToHorizontalIsAtMostNinety() {
            for (var a = -720f; a <= 720f; a += 7.3f) {
                var d = HorizontalRules.DistanceToHorizontal(a);
                Assert.GreaterOrEqual(d, 0f);
                Assert.LessOrEqual(d, 90.0001f);
            }
        }
    }

    public sealed class LockSwitchStateTests {
        private const float Frame = 1f / 60f;

        private static void Hold(LockSwitchState s, float angle, float seconds) {
            for (var t = 0f; t < seconds; t += Frame) s.Tick(angle, Frame);
        }

        [Test]
        public void StartsOff() {
            var s = new LockSwitchState();
            Assert.AreEqual(LockSwitchPhase.Off, s.Phase);
            Assert.IsFalse(s.TryPress());
        }

        [Test]
        public void LitOnlyAfterHorizontalAndStillForConfiguredTime() {
            var s = new LockSwitchState(3f, 0.2f);
            Hold(s, 0f, 0.1f);
            Assert.AreEqual(LockSwitchPhase.Off, s.Phase);
            Hold(s, 0f, 0.2f);
            Assert.AreEqual(LockSwitchPhase.Lit, s.Phase);
        }

        [Test]
        public void SweepingPastHorizontalNeverLights() {
            var s = new LockSwitchState(3f, 0.2f);
            // 프레임당 2도로 회전(RotateBlock 기본 속도)하며 수평을 여러 번 지난다.
            for (var i = 0; i < 400; i++) {
                s.Tick(i * 2f, Frame);
                Assert.AreNotEqual(LockSwitchPhase.Lit, s.Phase, "frame " + i);
            }
        }

        [Test]
        public void StillButNotHorizontalStaysOff() {
            var s = new LockSwitchState();
            Hold(s, 45f, 2f);
            Assert.AreEqual(LockSwitchPhase.Off, s.Phase);
        }

        [Test]
        public void HorizontalAt180AlsoLights() {
            var s = new LockSwitchState();
            Hold(s, 180f, 0.5f);
            Assert.IsTrue(s.IsLit);
        }

        [Test]
        public void ResumingRotationTurnsLightOffAgain() {
            var s = new LockSwitchState();
            Hold(s, 0f, 0.5f);
            Assert.IsTrue(s.IsLit);
            s.Tick(2f, Frame);
            Assert.AreEqual(LockSwitchPhase.Off, s.Phase);
        }

        [Test]
        public void StillnessCountsAcrossFullTurnBoundary() {
            var s = new LockSwitchState();
            for (var t = 0f; t < 0.5f; t += Frame) s.Tick(t % 2 < 1 ? 359.99f : 0.01f, Frame);
            Assert.IsTrue(s.IsLit);
        }

        [Test]
        public void ZeroDeltaTimeIsIgnored() {
            var s = new LockSwitchState();
            Hold(s, 0f, 0.1f);
            Assert.IsFalse(s.Tick(0f, 0f));
            Assert.IsFalse(s.Tick(90f, 0f));
            Hold(s, 0f, 0.15f);
            Assert.IsTrue(s.IsLit);
        }

        [Test]
        public void PressRequiresLit_ThenLatchesForever() {
            var s = new LockSwitchState();
            Hold(s, 0f, 0.5f);
            Assert.IsTrue(s.TryPress());
            Assert.AreEqual(LockSwitchPhase.Pressed, s.Phase);
            Assert.IsFalse(s.TryPress());
            Hold(s, 90f, 1f); // 발판이 다시 돌아도
            Assert.AreEqual(LockSwitchPhase.Pressed, s.Phase);
            Hold(s, 0f, 1f);
            Assert.AreEqual(LockSwitchPhase.Pressed, s.Phase);
        }

        [Test]
        public void PressWhileOffFails() {
            var s = new LockSwitchState();
            Hold(s, 90f, 1f);
            Assert.IsFalse(s.TryPress());
            Assert.AreEqual(LockSwitchPhase.Off, s.Phase);
        }

        [Test]
        public void TickReportsOnlyPhaseChanges() {
            var s = new LockSwitchState();
            var changes = 0;
            for (var t = 0f; t < 1f; t += Frame) if (s.Tick(0f, Frame)) changes++;
            Assert.AreEqual(1, changes);
        }
    }
}

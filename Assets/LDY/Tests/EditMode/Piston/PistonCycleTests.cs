using LDY.Piston;
using NUnit.Framework;

namespace LDY.Tests {
    public sealed class PistonCycleTests {
        private const float Dt = 0.01f;
        private const float Stroke = 3f;

        // 하강 10/s, 상승 2/s, 아래 대기 0.5s, 위 대기 1s, 시작 지연 0.5s
        private static PistonCycle Cycle() => new PistonCycle(new PistonTiming(10f, 2f, 0.5f, 1f, 0.5f));

        private static float RunUntil(PistonCycle cycle, PistonPhase phase, float maxOffset = Stroke, bool stopper = false) {
            var time = 0f;
            for (var i = 0; i < 100000 && cycle.Phase != phase; i++) {
                cycle.Tick(Dt, maxOffset, stopper);
                time += Dt;
            }

            return time;
        }

        [Test]
        public void StartsIdleAtTop() {
            var cycle = Cycle();
            Assert.AreEqual(PistonPhase.Idle, cycle.Phase);
            Assert.AreEqual(0f, cycle.Offset);
        }

        [Test]
        public void FirstSlamWaitsIdlePlusStartDelay() {
            Assert.AreEqual(1.5f, RunUntil(Cycle(), PistonPhase.Slam), Dt * 1.5f);
        }

        [Test]
        public void FullCycle_TimesMatchSpeeds() {
            var cycle = Cycle();
            RunUntil(cycle, PistonPhase.Slam);
            Assert.AreEqual(Stroke / 10f, RunUntil(cycle, PistonPhase.Hold), Dt * 1.5f);
            Assert.AreEqual(Stroke, cycle.Offset, 1e-4f);
            Assert.AreEqual(0.5f, RunUntil(cycle, PistonPhase.Rise), Dt * 1.5f);
            Assert.AreEqual(Stroke / 2f, RunUntil(cycle, PistonPhase.Idle), Dt * 1.5f);
            Assert.AreEqual(0f, cycle.Offset);
            Assert.AreEqual(1f, RunUntil(cycle, PistonPhase.Slam), Dt * 1.5f);
        }

        [Test]
        public void Slam_NeverPassesMaxOffset() {
            var cycle = Cycle();
            RunUntil(cycle, PistonPhase.Slam);
            cycle.Tick(1f, 0.7f, false);
            Assert.AreEqual(0.7f, cycle.Offset, 1e-5f);
            Assert.AreEqual(PistonPhase.Hold, cycle.Phase);
        }

        [Test]
        public void Hold_OnStopper_StaysUntilRemoved_ThenSlamsAgain() {
            var cycle = Cycle();
            RunUntil(cycle, PistonPhase.Hold, 1f, true);
            for (var i = 0; i < 1000; i++) cycle.Tick(Dt, 1f, true);
            Assert.AreEqual(PistonPhase.Hold, cycle.Phase);
            Assert.AreEqual(1f, cycle.Offset, 1e-4f);

            cycle.Tick(Dt, Stroke, false);
            Assert.AreEqual(PistonPhase.Slam, cycle.Phase);
            RunUntil(cycle, PistonPhase.Hold);
            Assert.AreEqual(Stroke, cycle.Offset, 1e-4f);
            Assert.AreEqual(0.5f, RunUntil(cycle, PistonPhase.Rise), Dt * 1.5f);
        }

        [Test]
        public void ShrinkingRoom_PullsOffsetBack() {
            var cycle = Cycle();
            RunUntil(cycle, PistonPhase.Hold);
            cycle.Tick(Dt, 1.5f, false);
            Assert.AreEqual(1.5f, cycle.Offset, 1e-5f);
        }

        [Test]
        public void NegativeInputs_AreClamped() {
            var cycle = new PistonCycle(new PistonTiming(-1f, -1f, -1f, -1f, -1f));
            cycle.Tick(-5f, -2f, false);
            Assert.AreEqual(0f, cycle.Offset);
            cycle.Tick(Dt, Stroke, false);
            Assert.AreEqual(PistonPhase.Slam, cycle.Phase);
        }
    }
}

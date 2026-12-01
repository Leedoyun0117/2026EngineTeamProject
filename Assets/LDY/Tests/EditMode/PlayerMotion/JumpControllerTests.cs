using LDY.PlayerMotion.Core;
using NUnit.Framework;

namespace LDY.Tests.PlayerMotion {
    public sealed class JumpControllerTests {
        private const float Dt = JumpSim.Dt;
        private static readonly MotionTuning T = MotionTuning.Default;

        [TestCase(1, true)]
        [TestCase(5, true)]
        [TestCase(6, false)]
        [TestCase(10, false)]
        public void Coyote_AllowsJumpOnlyWithinWindowAfterLeavingGround(int airTicks, bool expected) {
            var c = new JumpController();
            c.Tick(Dt, true, 0f, false, true, T);
            for (var i = 1; i < airTicks; i++)
                c.Tick(Dt, false, -1f, false, true, T);

            c.Press();
            var step = c.Tick(Dt, false, -1f, true, true, T);

            Assert.That(airTicks * Dt, expected ? Is.LessThanOrEqualTo(T.CoyoteTime + 1e-4f) : Is.GreaterThan(T.CoyoteTime));
            Assert.That(step.Jumped, Is.EqualTo(expected));
        }

        [TestCase(0, true)]
        [TestCase(5, true)]
        [TestCase(6, false)]
        public void Buffer_PressBeforeLandingJumpsOnLanding(int ticksBeforeLanding, bool expected) {
            var c = new JumpController();
            c.Tick(Dt, false, -3f, false, true, T);
            c.Press();
            for (var i = 0; i < ticksBeforeLanding; i++)
                Assert.That(c.Tick(Dt, false, -3f, true, true, T).Jumped, Is.False);

            var landing = c.Tick(Dt, true, 0f, true, true, T);
            Assert.That(landing.Jumped, Is.EqualTo(expected));
        }

        [Test]
        public void Buffer_ConsumedAfterJump() {
            var c = new JumpController();
            c.Press();
            Assert.That(c.Tick(Dt, true, 0f, true, true, T).Jumped, Is.True);
            for (var i = 0; i < 10; i++)
                Assert.That(c.Tick(Dt, true, 0f, true, true, T).Jumped, Is.False);
        }

        [Test]
        public void Jump_NotAllowedWhileBlocked_AndClearPendingDropsRequest() {
            var c = new JumpController();
            c.Press();
            Assert.That(c.Tick(Dt, true, 0f, true, false, T).Jumped, Is.False);
            c.ClearPending();
            Assert.That(c.Tick(Dt, true, 0f, true, true, T).Jumped, Is.False);
        }

        [Test]
        public void Jump_GroundIgnoredRightAfterLaunch() {
            var c = new JumpController();
            c.Press();
            var launch = c.Tick(Dt, true, 0f, true, true, T);
            var next = c.Tick(Dt, true, launch.VelocityY, true, true, T);
            Assert.That(launch.Grounded, Is.False);
            Assert.That(next.Grounded, Is.False);
        }

        [Test]
        public void FullJump_ReachesConfiguredHeightAndApexTime() {
            var sim = new JumpSim(T);
            var peak = sim.JumpAndLand(_ => true);
            var bonus = JumpPhysics.ApexBonus(T.Launch.Gravity, T.ApexSpeedThreshold, T.ApexGravityMultiplier);
            Assert.That(peak, Is.EqualTo(T.JumpHeight + bonus).Within(0.06f));
            Assert.That(sim.PeakTime, Is.EqualTo(T.TimeToApex).Within(3 * Dt));
        }

        [Test]
        public void VariableJump_EarlyReleaseIsLower() {
            var full = new JumpSim(T).JumpAndLand(_ => true);
            var tap = new JumpSim(T).JumpAndLand(i => i < 2);
            Assert.That(tap, Is.GreaterThan(0.3f));
            Assert.That(tap, Is.LessThan(full * 0.6f));
        }

        [Test]
        public void VariableJump_CutHalvesRisingSpeedOnce() {
            var c = new JumpController();
            c.Press();
            c.Tick(Dt, true, 0f, true, true, T);
            var cut = c.Tick(Dt, false, 10f, false, true, T);
            var after = c.Tick(Dt, false, 8f, false, true, T);
            Assert.That(cut.VelocityY, Is.EqualTo(10f * T.JumpCutMultiplier).Within(1e-5f));
            Assert.That(after.VelocityY, Is.EqualTo(8f));
        }

        [Test]
        public void ReleaseAfterApex_DoesNotChangeHeight() {
            var full = new JumpSim(T).JumpAndLand(_ => true);
            var lateRelease = new JumpSim(T).JumpAndLand(i => i * Dt < T.TimeToApex + 0.06f);
            Assert.That(lateRelease, Is.EqualTo(full).Within(1e-4f));
        }
    }
}

using LDY.PlayerMotion.Core;
using NUnit.Framework;

namespace LDY.Tests.PlayerMotion {
    public sealed class JumpPhysicsTests {
        [Test]
        public void DefaultSettings_GiveExpectedGravityAndVelocity() {
            var launch = JumpPhysics.FromHeightAndTime(2.8f, 0.36f);
            Assert.That(launch.Gravity, Is.EqualTo(43.2099f).Within(1e-3f));
            Assert.That(launch.Velocity, Is.EqualTo(15.5556f).Within(1e-3f));
        }

        [TestCase(1f, 0.2f)]
        [TestCase(2.8f, 0.36f)]
        [TestCase(2.45f, 0.408f)]
        [TestCase(5f, 0.6f)]
        public void InverseMatchesInput(float height, float time) {
            var launch = JumpPhysics.FromHeightAndTime(height, time);
            Assert.That(JumpPhysics.Height(launch.Gravity, launch.Velocity), Is.EqualTo(height).Within(1e-4f));
            Assert.That(JumpPhysics.TimeToApex(launch.Gravity, launch.Velocity), Is.EqualTo(time).Within(1e-5f));
        }

        [TestCase(0f, 0.36f)]
        [TestCase(2.8f, 0f)]
        [TestCase(-1f, 0.3f)]
        public void InvalidInput_ReturnsZero(float height, float time) {
            var launch = JumpPhysics.FromHeightAndTime(height, time);
            Assert.That(launch.Gravity, Is.Zero);
            Assert.That(launch.Velocity, Is.Zero);
        }

        [Test]
        public void ApexBonus_IsSmallForDefaults() {
            var t = MotionTuning.Default;
            var bonus = JumpPhysics.ApexBonus(t.Launch.Gravity, t.ApexSpeedThreshold, t.ApexGravityMultiplier);
            Assert.That(bonus, Is.GreaterThan(0f).And.LessThan(0.05f));
        }
    }
}

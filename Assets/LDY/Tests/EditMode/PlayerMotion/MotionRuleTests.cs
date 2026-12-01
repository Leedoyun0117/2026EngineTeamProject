using LDY.PlayerMotion.Core;
using NUnit.Framework;

namespace LDY.Tests.PlayerMotion {
    public sealed class MotionRuleTests {
        private static readonly MotionTuning T = MotionTuning.Default;

        [Test]
        public void Gravity_FallUsesFallMultiplier() {
            Assert.That(GravityRule.Multiplier(false, -1f, T), Is.EqualTo(T.FallGravityMultiplier));
        }

        [Test]
        public void Gravity_NearApexIsWeaker() {
            Assert.That(GravityRule.Multiplier(false, T.ApexSpeedThreshold * 0.5f, T), Is.EqualTo(T.ApexGravityMultiplier));
            Assert.That(GravityRule.Multiplier(false, T.ApexSpeedThreshold + 1f, T), Is.EqualTo(1f));
        }

        [Test]
        public void Gravity_GroundedIsBase() {
            Assert.That(GravityRule.Multiplier(true, -1f, T), Is.EqualTo(1f));
        }

        [Test]
        public void Gravity_ClampsFallSpeed() {
            Assert.That(GravityRule.ClampFall(-30f, T.MaxFallSpeed), Is.EqualTo(-T.MaxFallSpeed));
            Assert.That(GravityRule.ClampFall(-3f, T.MaxFallSpeed), Is.EqualTo(-3f));
        }

        [TestCase(1f, true)]
        [TestCase(0.7f, true)]
        [TestCase(0.5f, false)]
        [TestCase(0f, false)]
        [TestCase(-1f, false)]
        public void Ground_ByNormalAngle(float normalY, bool expected) {
            Assert.That(ContactRules.IsGround(normalY, 0.65f), Is.EqualTo(expected));
        }

        [Test]
        public void Side_LowCornerAheadBlocksMovingInto() {
            Assert.That(ContactRules.BlocksSide(0.3f, 0f, -0.95f, 0.3f, 5f, 0.06f), Is.True);
        }

        [Test]
        public void Side_MovingAwayIsFree() {
            Assert.That(ContactRules.BlocksSide(0.3f, 0f, -0.95f, 0.3f, -5f, 0.06f), Is.False);
        }

        [Test]
        public void Side_FlatWallIsNotBlockedByRule() {
            Assert.That(ContactRules.BlocksSide(0.5f, 0f, -1f, 0f, 5f, 0.06f), Is.False);
        }

        [Test]
        public void Side_SupportingLedgeIsNotBlocked() {
            Assert.That(ContactRules.BlocksSide(1f, 1f, 0.6f, 0.8f, -5f, 0.06f), Is.False);
        }

        [Test]
        public void Side_TinyBumpWithinToleranceIsFree() {
            Assert.That(ContactRules.BlocksSide(0.03f, 0f, -0.9f, 0.4f, 5f, 0.06f), Is.False);
        }
    }
}

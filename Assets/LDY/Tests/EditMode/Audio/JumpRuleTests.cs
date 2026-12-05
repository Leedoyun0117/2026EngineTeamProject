using LDY.Audio.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public class JumpRuleTests {
        [Test]
        public void Takeoff_GroundedToAirWithUpSpeed() {
            Assert.IsTrue(JumpRule.IsTakeoff(true, false, 11f, JumpRule.DefaultMinUpVelocity));
        }

        [Test]
        public void WalkOffLedge_NoSound() {
            Assert.IsFalse(JumpRule.IsTakeoff(true, false, 0f, JumpRule.DefaultMinUpVelocity));
            Assert.IsFalse(JumpRule.IsTakeoff(true, false, -2f, JumpRule.DefaultMinUpVelocity));
        }

        [Test]
        public void StayingGroundedOrAirborne_NoSound() {
            Assert.IsFalse(JumpRule.IsTakeoff(true, true, 11f, JumpRule.DefaultMinUpVelocity));
            Assert.IsFalse(JumpRule.IsTakeoff(false, false, 11f, JumpRule.DefaultMinUpVelocity));
        }
    }
}

using LDY.StageFix.Core;
using NUnit.Framework;

namespace LDY.Tests.StageFix {
    public class OpacityCueRulesTests {
        [Test]
        public void NoCue_IsInvisible() => Assert.AreEqual(0f, OpacityCueRules.Alpha(OpacityCue.None, 1.23f));

        [Test]
        public void Aimable_IsFaintAndSteady() {
            Assert.AreEqual(OpacityCueRules.AimableAlpha, OpacityCueRules.Alpha(OpacityCue.Aimable, 0f), 1e-5f);
            Assert.AreEqual(OpacityCueRules.AimableAlpha, OpacityCueRules.Alpha(OpacityCue.Aimable, 7.7f), 1e-5f);
        }

        [Test]
        public void Aimed_IsStrongerThanAimableAndBlinks() {
            float min = float.MaxValue, max = float.MinValue;
            for (var i = 0; i < 200; i++) {
                var a = OpacityCueRules.Alpha(OpacityCue.Aimed, i * 0.01f);
                min = System.Math.Min(min, a);
                max = System.Math.Max(max, a);
            }

            Assert.Greater(min, OpacityCueRules.AimableAlpha);
            Assert.Greater(max - min, 0.3f);
            Assert.LessOrEqual(max, 1f + 1e-5f);
        }

        [Test]
        public void Resolve_AimedWinsThenRange() {
            Assert.AreEqual(OpacityCue.Aimed, OpacityCueRules.Resolve(true, true));
            Assert.AreEqual(OpacityCue.Aimed, OpacityCueRules.Resolve(false, true));
            Assert.AreEqual(OpacityCue.Aimable, OpacityCueRules.Resolve(true, false));
            Assert.AreEqual(OpacityCue.None, OpacityCueRules.Resolve(false, false));
        }

        [Test]
        public void Max_KeepsStrongerCue() {
            Assert.AreEqual(OpacityCue.Aimed, OpacityCueRules.Max(OpacityCue.Aimable, OpacityCue.Aimed));
            Assert.AreEqual(OpacityCue.Aimed, OpacityCueRules.Max(OpacityCue.Aimed, OpacityCue.None));
            Assert.AreEqual(OpacityCue.Aimable, OpacityCueRules.Max(OpacityCue.None, OpacityCue.Aimable));
        }
    }
}

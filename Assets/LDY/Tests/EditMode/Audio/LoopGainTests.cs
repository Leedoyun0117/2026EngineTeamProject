using LDY.Audio.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public class LoopGainTests {
        [Test]
        public void Step_FadeOutReachesZeroInFadeTime() {
            var g = 1f;
            for (var i = 0; i < 3; i++)
                g = LoopGain.Step(g, 0f, 0.1f, 0.05f, 0.3f);
            Assert.AreEqual(0f, g, 1e-4f);
        }

        [Test]
        public void Step_HalfwayAfterHalfFade() {
            Assert.AreEqual(0.5f, LoopGain.Step(1f, 0f, 0.05f, 0.05f, 0.1f), 1e-4f);
            Assert.AreEqual(0.5f, LoopGain.Step(0f, 1f, 0.15f, 0.3f, 0.3f), 1e-4f);
        }

        [Test]
        public void Step_DoesNotOvershootTarget() {
            Assert.AreEqual(0.4f, LoopGain.Step(0.3f, 0.4f, 1f, 0.3f, 0.3f), 1e-4f);
            Assert.AreEqual(0.4f, LoopGain.Step(0.5f, 0.4f, 1f, 0.3f, 0.3f), 1e-4f);
        }

        [Test]
        public void Step_ZeroDtKeepsValue() {
            Assert.AreEqual(0.7f, LoopGain.Step(0.7f, 0f, 0f, 0.1f, 0.1f), 1e-4f);
        }

        [Test]
        public void ByDistance_LouderWhenCloser_SilentBeyondMax() {
            Assert.AreEqual(1f, LoopGain.ByDistance(0f, 8f), 1e-4f);
            Assert.AreEqual(0.5f, LoopGain.ByDistance(4f, 8f), 1e-4f);
            Assert.Greater(LoopGain.ByDistance(2f, 8f), LoopGain.ByDistance(6f, 8f));
            Assert.AreEqual(0f, LoopGain.ByDistance(8f, 8f));
            Assert.AreEqual(0f, LoopGain.ByDistance(12f, 8f));
        }

        [Test]
        public void IsMoving_NeedsGroundAndSpeed() {
            Assert.IsTrue(LoopGain.IsMoving(true, 0.2f, 0.1f));
            Assert.IsTrue(LoopGain.IsMoving(true, -0.2f, 0.1f));
            Assert.IsFalse(LoopGain.IsMoving(true, 0.1f, 0.1f));
            Assert.IsFalse(LoopGain.IsMoving(true, 0.05f, 0.1f));
            Assert.IsFalse(LoopGain.IsMoving(false, 5f, 0.1f));
        }
    }
}

using LDY.Flow.Core;
using NUnit.Framework;

namespace LDY.Tests.Flow {
    public class ArrivalNodeProgressTests {
        private const float Hold = 1.2f;
        private const float Lead = 0.15f;

        [Test]
        public void NodeIsDarkWhileTheWindowSlidesIn() {
            Assert.IsFalse(ArrivalNodeProgress.At(0f, Hold, Lead).NodeLit);
            Assert.IsFalse(ArrivalNodeProgress.At(Lead - 0.01f, Hold, Lead).NodeLit);
        }

        [Test]
        public void NodeBlinksOnOffOnThenStaysLit() {
            var step = ArrivalNodeProgress.BlinkStepSeconds;
            Assert.IsTrue(ArrivalNodeProgress.At(Lead + step * 0.5f, Hold, Lead).NodeLit);
            Assert.IsFalse(ArrivalNodeProgress.At(Lead + step * 1.5f, Hold, Lead).NodeLit);
            Assert.IsTrue(ArrivalNodeProgress.At(Lead + step * 2.5f, Hold, Lead).NodeLit);
            Assert.IsTrue(ArrivalNodeProgress.At(Hold - 0.01f, Hold, Lead).NodeLit);
        }

        [Test]
        public void LiftIsDueExactlyWhenTheHoldEnds() {
            Assert.IsFalse(ArrivalNodeProgress.At(Hold - 0.001f, Hold, Lead).LiftDue);
            Assert.IsTrue(ArrivalNodeProgress.At(Hold, Hold, Lead).LiftDue);
            Assert.IsTrue(ArrivalNodeProgress.At(Hold + 5f, Hold, Lead).LiftDue);
        }

        [Test]
        public void ZeroHoldLiftsImmediately() {
            Assert.IsTrue(ArrivalNodeProgress.At(0f, 0f, Lead).LiftDue);
        }

        [Test]
        public void NoSlideMeansTheNodeBlinksFromTheFirstFrame() {
            Assert.IsTrue(ArrivalNodeProgress.At(0f, Hold, 0f).NodeLit);
        }

        [Test]
        public void LiftFlickersAndTheFirstStepIsVisible() {
            var step = ArrivalNodeProgress.LiftFlickerSeconds;
            Assert.IsTrue(ArrivalNodeProgress.LiftVisible(0f));
            Assert.IsFalse(ArrivalNodeProgress.LiftVisible(step * 1.5f));
            Assert.IsTrue(ArrivalNodeProgress.LiftVisible(step * 2.5f));
        }

        [Test]
        public void SkipFollowsTheSameArmRuleAsTheClearWindow() {
            Assert.IsFalse(ArrivalNodeProgress.CanSkip(0.1f, 0.2f));
            Assert.IsTrue(ArrivalNodeProgress.CanSkip(0.2f, 0.2f));
        }
    }
}

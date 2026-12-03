using LDY.Pause.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public class HoldTrackerTests {
        [Test]
        public void FiresOnlyAfterTheHoldTime() {
            var hold = new HoldTracker(0.3f);
            Assert.IsFalse(hold.Tick(true, true, 0.1f));
            Assert.IsFalse(hold.Tick(true, true, 0.1f));
            Assert.IsTrue(hold.Tick(true, true, 0.11f));
        }

        [Test]
        public void ReleasingEarlyCancels() {
            var hold = new HoldTracker(0.3f);
            hold.Tick(true, true, 0.25f);
            Assert.Greater(hold.Progress, 0f);
            Assert.IsFalse(hold.Tick(false, true, 0.1f));
            Assert.AreEqual(0f, hold.Progress);
            Assert.IsFalse(hold.Tick(true, true, 0.1f)); // 처음부터 다시 센다
        }

        [Test]
        public void FiresOnlyOncePerPress() {
            var hold = new HoldTracker(0.3f);
            Assert.IsTrue(hold.Tick(true, true, 0.3f));
            Assert.IsFalse(hold.Tick(true, true, 1f));
            hold.Tick(false, true, 0.016f);
            Assert.IsTrue(hold.Tick(true, true, 0.3f));
        }

        [Test]
        public void KeyAlreadyDownWhileNotAllowedIsIgnoredUntilReleased() {
            var hold = new HoldTracker(0.3f);
            Assert.IsFalse(hold.Tick(true, false, 1f));
            Assert.IsFalse(hold.Tick(true, true, 1f)); // 허용돼도 뗄 때까지 무시
            hold.Tick(false, true, 0.016f);
            Assert.IsTrue(hold.Tick(true, true, 0.3f));
        }

        [Test]
        public void BecomingNotAllowedMidHoldCancels() {
            var hold = new HoldTracker(0.3f);
            hold.Tick(true, true, 0.2f);
            Assert.IsFalse(hold.Tick(true, false, 0.2f));
            Assert.AreEqual(0f, hold.Progress);
            Assert.IsFalse(hold.Tick(true, true, 1f));
        }

        [Test]
        public void ProgressRisesToOne() {
            var hold = new HoldTracker(0.4f);
            hold.Tick(true, true, 0.1f);
            Assert.AreEqual(0.25f, hold.Progress, 1e-4f);
            hold.Tick(true, true, 0.3f);
            Assert.AreEqual(1f, hold.Progress, 1e-4f);
        }

        [Test]
        public void ZeroSecondsFiresImmediately() {
            var hold = new HoldTracker(0f);
            Assert.IsTrue(hold.Tick(true, true, 0.016f));
        }
    }
}

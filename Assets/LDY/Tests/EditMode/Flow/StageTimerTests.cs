using LDY.Flow.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public class StageTimerTests {
        [Test]
        public void StartsAtZero() {
            Assert.AreEqual(0d, new StageTimer().Elapsed);
        }

        [Test]
        public void CountsOnlyWhileRunning() {
            var timer = new StageTimer();
            Assert.IsTrue(timer.Tick(0.5f, true));
            Assert.IsFalse(timer.Tick(3f, false));
            Assert.IsTrue(timer.Tick(0.25f, true));
            Assert.AreEqual(0.75d, timer.Elapsed, 1e-6);
        }

        [Test]
        public void IgnoresZeroAndNegativeSteps() {
            var timer = new StageTimer();
            Assert.IsFalse(timer.Tick(0f, true));
            Assert.IsFalse(timer.Tick(-1f, true));
            Assert.AreEqual(0d, timer.Elapsed);
        }

        [Test]
        public void ResetGoesBackToZero() {
            var timer = new StageTimer();
            timer.Tick(12.3f, true);
            timer.Reset();
            Assert.AreEqual(0d, timer.Elapsed);
            timer.Tick(1f, true);
            Assert.AreEqual(1d, timer.Elapsed, 1e-6);
        }

        [TestCase(0d, "00:00.0")]
        [TestCase(0.09d, "00:00.0")]
        [TestCase(0.1d, "00:00.1")]
        [TestCase(12.3d, "00:12.3")]
        [TestCase(59.99d, "00:59.9")]
        [TestCase(60d, "01:00.0")]
        [TestCase(62.3d, "01:02.3")]
        [TestCase(754.5d, "12:34.5")]
        [TestCase(-5d, "00:00.0")]
        public void FormatsMinutesSecondsAndTenths(double seconds, string text) {
            Assert.AreEqual(text, StageTimeFormat.Format(seconds));
        }

        [Test]
        public void StopsAtTheLargestDisplayableTime() {
            Assert.AreEqual("99:59.9", StageTimeFormat.Format(99 * 60 + 59.95));
            Assert.AreEqual("99:59.9", StageTimeFormat.Format(1e9));
        }

        [Test]
        public void WidthNeverChanges() {
            foreach (var seconds in new[] { 0d, 9.9d, 10d, 59.9d, 60d, 599.9d, 6000d })
                Assert.AreEqual(7, StageTimeFormat.Format(seconds).Length, seconds.ToString());
        }
    }
}

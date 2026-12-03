using LDY.Flow.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public class UiSlideMathTests {
        [Test]
        public void EaseOutCubicHitsTheEndsAndClamps() {
            Assert.AreEqual(0f, UiSlideMath.EaseOutCubic(0f), 1e-6f);
            Assert.AreEqual(1f, UiSlideMath.EaseOutCubic(1f), 1e-6f);
            Assert.AreEqual(0f, UiSlideMath.EaseOutCubic(-3f), 1e-6f);
            Assert.AreEqual(1f, UiSlideMath.EaseOutCubic(3f), 1e-6f);
        }

        [Test]
        public void EaseOutIsFastAtFirstAndSlowAtTheEnd() {
            Assert.Greater(UiSlideMath.EaseOutCubic(0.5f), 0.5f);
            var early = UiSlideMath.EaseOutCubic(0.1f) - UiSlideMath.EaseOutCubic(0f);
            var late = UiSlideMath.EaseOutCubic(1f) - UiSlideMath.EaseOutCubic(0.9f);
            Assert.Greater(early, late);
        }

        [Test]
        public void StartsAtFullTravelAndLandsOnZero() {
            Assert.AreEqual(24f, UiSlideMath.Offset(0f, 0.15f, 24f));
            Assert.AreEqual(0f, UiSlideMath.Offset(0.15f, 0.15f, 24f));
            Assert.AreEqual(0f, UiSlideMath.Offset(5f, 0.15f, 24f));
        }

        [Test]
        public void OffsetIsAlwaysAWholePixelAndNeverRises() {
            var previous = float.MaxValue;
            for (var step = 0; step <= 30; step++) {
                var offset = UiSlideMath.Offset(step * 0.005f, 0.15f, 24f);
                Assert.AreEqual(UnityRound(offset), offset, 0f);
                Assert.LessOrEqual(offset, previous);
                Assert.GreaterOrEqual(offset, 0f);
                previous = offset;
            }
        }

        [Test]
        public void NoMotionWhenDurationOrTravelIsZero() {
            Assert.AreEqual(0f, UiSlideMath.Offset(0f, 0f, 24f));
            Assert.AreEqual(0f, UiSlideMath.Offset(0f, 0.15f, 0f));
            Assert.IsTrue(UiSlideMath.IsDone(0f, 0f));
            Assert.IsFalse(UiSlideMath.IsDone(0.1f, 0.15f));
        }

        [Test]
        public void ExitGoesFromRestToFullTravelAndStaysIntegerPixels() {
            Assert.AreEqual(0f, UiSlideMath.ExitOffset(0f, 0.15f, 24f));
            Assert.AreEqual(24f, UiSlideMath.ExitOffset(0.15f, 0.15f, 24f));
            Assert.AreEqual(24f, UiSlideMath.ExitOffset(9f, 0.15f, 24f));
            for (var t = 0f; t <= 0.15f; t += 0.01f) {
                var offset = UiSlideMath.ExitOffset(t, 0.15f, 24f);
                Assert.AreEqual(UnityRound(offset), offset);
                Assert.GreaterOrEqual(offset, 0f);
                Assert.LessOrEqual(offset, 24f);
            }
        }

        [Test]
        public void ExitStartsSlowAndSpeedsUp() {
            var early = UiSlideMath.ExitOffset(0.05f, 0.15f, 24f);
            var late = UiSlideMath.ExitOffset(0.10f, 0.15f, 24f) - early;
            Assert.Less(early, late);
        }

        [Test]
        public void ExitWithoutDurationFinishesAtOnceAndWithoutTravelDoesNotMove() {
            Assert.AreEqual(24f, UiSlideMath.ExitOffset(0f, 0f, 24f));
            Assert.AreEqual(0f, UiSlideMath.ExitOffset(0.1f, 0.15f, 0f));
        }

        private static float UnityRound(float value) => (float)System.Math.Round(value);
    }
}

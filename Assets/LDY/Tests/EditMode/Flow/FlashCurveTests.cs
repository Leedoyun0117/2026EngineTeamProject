using LDY.Flow.Core;
using NUnit.Framework;

namespace LDY.Tests.Flow {
    public class FlashCurveTests {
        private const float Total = 0.35f;

        [Test]
        public void RiseAndFallAddUpToTheTotal() {
            Assert.AreEqual(Total, FlashCurve.RiseSeconds(Total) + FlashCurve.FallSeconds(Total), 1e-6f);
        }

        [Test]
        public void RiseIsShortAndFallIsLongEnoughToSee() {
            // 60fps 기준: 올라감은 몇 프레임, 줄어듦은 열 프레임 이상
            Assert.LessOrEqual(FlashCurve.RiseSeconds(Total), 0.07f);
            Assert.GreaterOrEqual(FlashCurve.FallSeconds(Total) * 60f, 10f);
            Assert.Greater(FlashCurve.FallSeconds(Total), FlashCurve.RiseSeconds(Total) * 3f);
        }

        [Test]
        public void RiseGoesFromDarkToFullAndClamps() {
            Assert.AreEqual(0f, FlashCurve.RiseAlpha(0f, 0.05f), 1e-6f);
            Assert.AreEqual(0.5f, FlashCurve.RiseAlpha(0.025f, 0.05f), 1e-6f);
            Assert.AreEqual(1f, FlashCurve.RiseAlpha(0.05f, 0.05f), 1e-6f);
            Assert.AreEqual(1f, FlashCurve.RiseAlpha(9f, 0.05f), 1e-6f);
            Assert.AreEqual(0f, FlashCurve.RiseAlpha(-1f, 0.05f), 1e-6f);
        }

        [Test]
        public void FallGoesFromFullToDarkAndClamps() {
            Assert.AreEqual(1f, FlashCurve.FallAlpha(0f, 0.3f), 1e-6f);
            Assert.AreEqual(0f, FlashCurve.FallAlpha(0.3f, 0.3f), 1e-6f);
            Assert.AreEqual(0f, FlashCurve.FallAlpha(9f, 0.3f), 1e-6f);
            Assert.AreEqual(1f, FlashCurve.FallAlpha(-1f, 0.3f), 1e-6f);
        }

        [Test]
        public void FallNeverRisesAndEasesOut() {
            var last = 1f;
            for (var t = 0f; t <= 0.3f; t += 0.005f) {
                var alpha = FlashCurve.FallAlpha(t, 0.3f);
                Assert.LessOrEqual(alpha, last + 1e-6f);
                last = alpha;
            }

            // (1-t)^2: 중간 시점에는 직선(0.5)보다 어둡고, 바로 직후 한 프레임에 뚝 떨어지지 않는다
            Assert.AreEqual(0.25f, FlashCurve.FallAlpha(0.15f, 0.3f), 1e-6f);
            Assert.Greater(FlashCurve.FallAlpha(1f / 60f, 0.3f), 0.85f);
        }

        [Test]
        public void ZeroLengthPartsJumpStraightToTheirEnd() {
            Assert.AreEqual(1f, FlashCurve.RiseAlpha(0f, 0f));
            Assert.AreEqual(0f, FlashCurve.FallAlpha(0f, 0f));
            Assert.IsTrue(FlashCurve.IsDone(0f, 0f));
            Assert.IsFalse(FlashCurve.IsDone(0.01f, 0.05f));
            Assert.IsTrue(FlashCurve.IsDone(0.05f, 0.05f));
        }

        [Test]
        public void NegativeTotalIsTreatedAsZero() {
            Assert.AreEqual(0f, FlashCurve.RiseSeconds(-1f));
            Assert.AreEqual(0f, FlashCurve.FallSeconds(-1f));
        }
    }
}

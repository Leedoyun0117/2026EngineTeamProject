using LDY.Flow.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public class TvShapeTests {
        private const int W = 640;
        private const int H = 360;

        [Test]
        public void FullyOnShowsTheWholeScreen() {
            var window = TvShape.Compute(1f, W, H);
            Assert.IsTrue(window.Visible);
            Assert.AreEqual(0, window.Left);
            Assert.AreEqual(W, window.Right);
            Assert.AreEqual(0, window.Bottom);
            Assert.AreEqual(H, window.Top);
            Assert.IsFalse(window.Bright);
        }

        [Test]
        public void FullyOffShowsNothing() {
            Assert.IsFalse(TvShape.Compute(0f, W, H).Visible);
            Assert.IsFalse(TvShape.Compute(-1f, W, H).Visible);
            Assert.IsFalse(TvShape.Compute(0.5f, 0, H).Visible);
        }

        [Test]
        public void SquashesVerticallyBeforeTheWidthChanges() {
            var half = TvShape.Compute(0.65f, W, H);
            Assert.AreEqual(W, half.Width);
            Assert.Less(half.Height, H);
            Assert.Greater(half.Height, 1);
        }

        [Test]
        public void ReachesAFullWidthLineThenShrinksToACenterDot() {
            var line = TvShape.Compute(TvShape.LineSplit, W, H);
            Assert.AreEqual(W, line.Width);
            Assert.AreEqual(TvShape.LineUnits, line.Height);
            Assert.IsTrue(line.Bright);

            var narrow = TvShape.Compute(0.03f, W, H);
            Assert.AreEqual(TvShape.LineUnits, narrow.Height);
            Assert.Less(narrow.Width, 100);
            Assert.AreEqual(narrow.Left, W - narrow.Right, 1);
            Assert.AreEqual(narrow.Bottom, H - narrow.Top, 1);
        }

        [Test]
        public void TheLastVisibleStepIsAtLeastOnePixel() {
            var dot = TvShape.Compute(0.0001f, W, H);
            Assert.IsTrue(dot.Visible);
            Assert.GreaterOrEqual(dot.Width, 1);
            Assert.GreaterOrEqual(dot.Height, 1);
        }

        [Test]
        public void WindowShrinksMonotonicallyAsItTurnsOff() {
            var width = int.MaxValue;
            var height = int.MaxValue;
            for (var step = 100; step >= 1; step--) {
                var window = TvShape.Compute(step / 100f, W, H);
                Assert.LessOrEqual(window.Width, width);
                Assert.LessOrEqual(window.Height, height);
                width = window.Width;
                height = window.Height;
            }
        }

        [Test]
        public void WindowStaysInsideTheScreenAndOnWholePixels() {
            for (var step = 1; step <= 100; step++) {
                var window = TvShape.Compute(step / 100f, 641, 361);
                Assert.GreaterOrEqual(window.Left, 0);
                Assert.LessOrEqual(window.Right, 641);
                Assert.GreaterOrEqual(window.Bottom, 0);
                Assert.LessOrEqual(window.Top, 361);
            }
        }

        [TestCase(640, 360, 1)]
        [TestCase(1280, 720, 2)]
        [TestCase(1920, 1080, 3)]
        [TestCase(1366, 768, 2)]
        [TestCase(2560, 1080, 3)]
        [TestCase(320, 180, 1)]
        public void IntegerScaleNeverRoundsUp(int width, int height, int factor) {
            Assert.AreEqual(factor, IntegerScale.Factor(width, height));
        }
    }

    public class TvOpennessTests {
        [Test]
        public void StartsOpenAndIdle() {
            var tv = new TvOpenness();
            Assert.IsTrue(tv.IsOpen);
            Assert.IsFalse(tv.IsClosed);
            Assert.AreEqual(TvDirection.None, tv.Direction);
        }

        [Test]
        public void ClosingTakesTheOffDuration() {
            var tv = new TvOpenness();
            tv.Close();
            Assert.IsFalse(tv.IsOpen);
            tv.Tick(0.125f, 0.25f, 0.25f);
            Assert.AreEqual(0.5f, tv.Value, 1e-5f);
            Assert.IsFalse(tv.IsClosed);
            tv.Tick(0.125f, 0.25f, 0.25f);
            Assert.IsTrue(tv.IsClosed);
            Assert.AreEqual(TvDirection.None, tv.Direction);
        }

        [Test]
        public void OpeningTakesTheOnDuration() {
            var tv = new TvOpenness();
            tv.Close();
            tv.Tick(1f, 0.25f, 0.5f);
            tv.Open();
            tv.Tick(0.25f, 0.25f, 0.5f);
            Assert.AreEqual(0.5f, tv.Value, 1e-5f);
            tv.Tick(0.25f, 0.25f, 0.5f);
            Assert.IsTrue(tv.IsOpen);
            Assert.AreEqual(TvDirection.None, tv.Direction);
        }

        [Test]
        public void ClosingWhileOpeningContinuesFromTheCurrentShape() {
            var tv = new TvOpenness();
            tv.Close();
            tv.Tick(1f, 0.25f, 0.25f);
            tv.Open();
            tv.Tick(0.125f, 0.25f, 0.25f);
            var middle = tv.Value;
            Assert.AreEqual(0.5f, middle, 1e-5f);
            tv.Close();
            tv.Tick(0.0625f, 0.25f, 0.25f);
            Assert.AreEqual(middle - 0.25f, tv.Value, 1e-5f);
        }

        [Test]
        public void ZeroDurationFinishesInOneTick() {
            var tv = new TvOpenness();
            tv.Close();
            tv.Tick(0f, 0f, 0f);
            Assert.IsTrue(tv.IsClosed);
            tv.Open();
            tv.Tick(0f, 0f, 0f);
            Assert.IsTrue(tv.IsOpen);
        }

        [Test]
        public void SnapOpenCancelsAnyAnimation() {
            var tv = new TvOpenness();
            tv.Close();
            tv.Tick(0.1f, 0.25f, 0.25f);
            tv.SnapOpen();
            Assert.IsTrue(tv.IsOpen);
            Assert.AreEqual(TvDirection.None, tv.Direction);
        }

        [Test]
        public void SnapClosedThenOpenPlaysTheWholeTurnOnFromBlack() {
            var tv = new TvOpenness();
            tv.SnapClosed();
            Assert.IsTrue(tv.IsClosed);
            Assert.IsFalse(tv.IsOpen);
            Assert.AreEqual(TvDirection.None, tv.Direction);

            tv.Open();
            Assert.AreEqual(TvDirection.Opening, tv.Direction);
            tv.Tick(0.125f, 0.25f, 0.25f);
            Assert.AreEqual(0.5f, tv.Value, 1e-5f);
            Assert.IsFalse(tv.IsOpen);
            tv.Tick(0.125f, 0.25f, 0.25f);
            Assert.IsTrue(tv.IsOpen);
        }

        [Test]
        public void CloseWhenAlreadyClosedStaysIdle() {
            var tv = new TvOpenness();
            tv.Close();
            tv.Tick(1f, 0.25f, 0.25f);
            tv.Close();
            Assert.AreEqual(TvDirection.None, tv.Direction);
            Assert.IsTrue(tv.IsClosed);
        }
    }
}

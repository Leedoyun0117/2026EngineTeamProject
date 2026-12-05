using System.Linq;
using LDY.Piston;
using NUnit.Framework;

namespace LDY.Tests {
    public sealed class PistonGateTests {
        // 2-2: 머리 3x1.2, 천장 쪽 대기 y 7.2~8.4, 길 y 6.1~7.1, 아래로 1.2칸 찍음
        private const float RestBottom = 7.2f, RestTop = 8.4f, BandMin = 6.1f, BandMax = 7.1f, Stroke = 1.2f;

        private static PistonTiming Timing(float idle) => new PistonTiming(14f, 2.5f, 1f, idle, 0f);

        [Test]
        public void CrossingTimeIsHeadWidthPlusBulletCircleOverSpeed() {
            Assert.AreEqual((3f + 0.26f) / 3f, PistonGate.CrossingSeconds(3f, 0.13f, 3f), 1e-5f);
            Assert.IsTrue(float.IsPositiveInfinity(PistonGate.CrossingSeconds(3f, 0.13f, 0f)));
        }

        [Test]
        public void DownClearLimitIsGapBetweenHeadBottomAndBand() {
            Assert.AreEqual(0.1f, PistonGate.ClearOffsetLimit(RestBottom, RestTop, BandMin, BandMax, PistonDirection.Down), 1e-5f);
        }

        [Test]
        public void DownClearLimitIsNegativeWhenRestOverlapsBand() {
            Assert.Less(PistonGate.ClearOffsetLimit(5f, 8f, BandMin, BandMax, PistonDirection.Down), 0f);
        }

        [Test]
        public void UpClearLimitUsesHeadTop() {
            Assert.AreEqual(0.1f, PistonGate.ClearOffsetLimit(3.8f, 6f, BandMin, BandMax, PistonDirection.Up), 1e-5f);
        }

        [Test]
        public void StrokeOfOnePointTwoCoversWholeBand() {
            var (lo, hi) = PistonGate.CoverOffsetRange(RestBottom, RestTop, BandMin, BandMax, PistonDirection.Down);
            Assert.AreEqual(1.1f, lo, 1e-5f);
            Assert.AreEqual(1.3f, hi, 1e-5f);
            Assert.That(Stroke, Is.InRange(lo, hi));
        }

        [Test]
        public void ShortHeadCannotCoverBand() {
            var (lo, hi) = PistonGate.CoverOffsetRange(7.2f, 8.0f, BandMin, BandMax, PistonDirection.Down);
            Assert.Greater(lo, hi);
        }

        [Test]
        public void RequiredIdleMeetsRequiredOpenAndRoundsUp() {
            var clear = 0.1f;
            var required = (3f + 0.26f) / 3f + 0.5f;
            var idle = PistonGate.RequiredIdle(Timing(0f), clear, required);
            Assert.AreEqual(1.55f, idle, 1e-4f);
            Assert.GreaterOrEqual(PistonGate.OpenSeconds(Timing(idle), clear), required);
            Assert.Less(PistonGate.OpenSeconds(Timing(idle - 0.05f), clear), required);
        }

        [Test]
        public void OpenWindowLengthMatchesOpenSeconds() {
            var t = Timing(1.55f);
            var windows = PistonGate.OpenWindows(t, Stroke, 0.1f, 3);
            Assert.AreEqual(3, windows.Count);
            Assert.AreEqual(0f, windows[0].Start, 1e-5f);
            Assert.AreEqual(1.55f + 0.1f / 14f, windows[0].End, 1e-4f);
            Assert.AreEqual(PistonGate.OpenSeconds(t, 0.1f), windows[1].Length, 1e-4f);
            Assert.AreEqual(PistonGate.OpenSeconds(t, 0.1f), windows[2].Length, 1e-4f);
        }

        [Test]
        public void WindowsRepeatEveryPeriod() {
            var t = Timing(1.55f);
            var windows = PistonGate.OpenWindows(t, Stroke, 0.1f, 3);
            var period = PistonGate.Period(t, Stroke);
            Assert.AreEqual(period, windows[2].Start - windows[1].Start, 1e-4f);
        }

        [Test]
        public void ClosedWindowSitsBetweenOpenWindows() {
            var t = Timing(1.55f);
            var open = PistonGate.OpenWindows(t, Stroke, 0.1f, 2);
            var closed = PistonGate.ClosedWindows(t, Stroke, 1.1f, 2);
            Assert.GreaterOrEqual(closed[0].Start, open[0].End);
            Assert.LessOrEqual(closed[0].End, open[1].Start);
            Assert.Greater(closed[0].Length, t.HoldTime - 0.01f);
        }

        [Test]
        public void FireWindowKeepsWholeCrossingInsideOpenWindow() {
            var t = Timing(1.55f);
            var open = PistonGate.OpenWindows(t, Stroke, 0.1f, 3);
            const float enter = 2.64f, leave = 3.73f;
            var fire = PistonGate.FireWindows(open, enter, leave);
            Assert.IsNotEmpty(fire);
            foreach (var w in fire) {
                Assert.GreaterOrEqual(w.Length, 0f);
                var ok = open.Any(o => w.Start + enter >= o.Start - 1e-4f && w.End + leave <= o.End + 1e-4f);
                Assert.IsTrue(ok);
            }
        }

        [Test]
        public void FireWindowWidthIsOpenLengthMinusCrossing() {
            var t = Timing(1.55f);
            var open = PistonGate.OpenWindows(t, Stroke, 0.1f, 3);
            var fire = PistonGate.FireWindows(open, 2.64f, 3.73f);
            Assert.AreEqual(PistonGate.OpenSeconds(t, 0.1f) - 1.09f, fire.Last().Length, 1e-3f);
        }
    }
}

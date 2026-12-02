using System.Collections.Generic;
using System.Linq;
using LDY.Hud.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public class StopCueRulesTests {
        // ---- 외곽선 굵기·색 ----

        [Test]
        public void WidthOneIsTheOldThinOutline() {
            Assert.AreEqual(4, OutlineStyleRules.Offsets(1).Count);
        }

        [TestCase(1, 4)]
        [TestCase(2, 20)]
        [TestCase(3, 36)]
        public void OffsetsFillTheDisc(int width, int count) {
            var offsets = OutlineStyleRules.Offsets(width);
            Assert.AreEqual(count, offsets.Count);
            Assert.IsFalse(offsets.Any(c => c.X == 0 && c.Y == 0));
            Assert.AreEqual(offsets.Count, offsets.Distinct().Count());
            Assert.IsTrue(offsets.Contains(new PixelCell(width, 0)));
            Assert.IsTrue(offsets.Contains(new PixelCell(0, -width)));
        }

        [Test]
        public void SelectedIsThickerAndWidthIsCapped() {
            Assert.AreEqual(2, OutlineStyleRules.Width(false, 2, 1));
            Assert.AreEqual(3, OutlineStyleRules.Width(true, 2, 1));
            Assert.AreEqual(OutlineStyleRules.MaxWidth, OutlineStyleRules.Width(true, 3, 2));
            Assert.AreEqual(1, OutlineStyleRules.Width(false, 0, 0));
        }

        [Test]
        public void StrengthZeroKeepsColorAndMoreStrengthIsMoreVivid() {
            OutlineStyleRules.Strengthen(0.5f, 0.55f, 0.6f, 0f, out var r, out var g, out var b);
            Assert.AreEqual(0.5f, r, 1e-5f);
            Assert.AreEqual(0.55f, g, 1e-5f);
            Assert.AreEqual(0.6f, b, 1e-5f);

            OutlineStyleRules.Strengthen(0.7f, 0.4f, 0.2f, 0.5f, out var r2, out var g2, out var b2);
            Assert.Greater(r2 - b2, 0.7f - 0.2f);
            Assert.GreaterOrEqual(r2, 0.7f);
            Assert.LessOrEqual(r2, 1f);
            Assert.GreaterOrEqual(b2, 0f);
            Assert.GreaterOrEqual(g2, b2);
        }

        // ---- 테두리 칸 ----

        [TestCase(5, 4)]
        [TestCase(6, 6)]
        [TestCase(2, 2)]
        [TestCase(20, 3)]
        public void PerimeterVisitsEveryBorderCellOnce(int w, int h) {
            var cells = StopRingRules.Perimeter(w, h);
            Assert.AreEqual(2 * w + 2 * h - 4, cells.Length);
            Assert.AreEqual(cells.Length, cells.Distinct().Count());
            foreach (var c in cells) {
                Assert.IsTrue(c.X == 0 || c.Y == 0 || c.X == w - 1 || c.Y == h - 1, $"{c.X},{c.Y}");
                Assert.IsTrue(c.X >= 0 && c.X < w && c.Y >= 0 && c.Y < h);
            }
        }

        [Test]
        public void PerimeterStartsTopCenterAndGoesLeftCounterClockwise() {
            var odd = StopRingRules.Perimeter(7, 5);
            Assert.AreEqual(new PixelCell(3, 4), odd[0]);
            Assert.AreEqual(new PixelCell(2, 4), odd[1]);
            var even = StopRingRules.Perimeter(6, 5);
            Assert.AreEqual(new PixelCell(2, 4), even[0]);
            Assert.AreEqual(new PixelCell(1, 4), even[1]);

            // 위쪽 왼쪽 모서리 → 왼쪽 변을 따라 아래로 → 아래 변을 오른쪽으로 → 오른쪽 변을 위로 → 위쪽 오른쪽 절반
            var cells = StopRingRules.Perimeter(7, 5);
            Assert.AreEqual(new PixelCell(0, 4), cells[3]);
            Assert.AreEqual(new PixelCell(0, 3), cells[4]);
            Assert.AreEqual(new PixelCell(0, 0), cells[7]);
            Assert.AreEqual(new PixelCell(6, 0), cells[13]);
            Assert.AreEqual(new PixelCell(6, 4), cells[17]);
            Assert.AreEqual(new PixelCell(4, 4), cells[cells.Length - 1]);
        }

        [Test]
        public void FilledCellsStepsByWholeCellsAndFinishesExactlyAtOne() {
            Assert.AreEqual(0, StopRingRules.FilledCells(0f, 20));
            Assert.AreEqual(0, StopRingRules.FilledCells(-1f, 20));
            Assert.AreEqual(0, StopRingRules.FilledCells(float.NaN, 20));
            Assert.AreEqual(0, StopRingRules.FilledCells(0.049f, 20));
            Assert.AreEqual(1, StopRingRules.FilledCells(0.05f, 20));
            Assert.AreEqual(10, StopRingRules.FilledCells(0.5f, 20));
            Assert.AreEqual(19, StopRingRules.FilledCells(0.999f, 20));
            Assert.AreEqual(20, StopRingRules.FilledCells(1f, 20));
            Assert.AreEqual(20, StopRingRules.FilledCells(3f, 20));
            Assert.AreEqual(0, StopRingRules.FilledCells(0.5f, 0));

            var previous = 0;
            for (var i = 0; i <= 100; i++) {
                var filled = StopRingRules.FilledCells(i / 100f, 37);
                Assert.GreaterOrEqual(filled, previous);
                Assert.LessOrEqual(filled - previous, 1);
                previous = filled;
            }
        }

        [Test]
        public void MarqueeMovesOneCellPerStepAtConstantSpacing() {
            const int spacing = 6, dash = 3;
            for (var step = 0; step < 12; step++) {
                var lit = Enumerable.Range(0, 24).Where(i => StopRingRules.MarqueeLit(i, step, spacing, dash)).ToArray();
                Assert.AreEqual(12, lit.Length);
                Assert.IsTrue(lit.Contains(step + 1));
            }

            Assert.IsTrue(StopRingRules.MarqueeLit(0, 0, 6, 3));
            Assert.IsFalse(StopRingRules.MarqueeLit(3, 0, 6, 3));
            Assert.IsTrue(StopRingRules.MarqueeLit(1, 1, 6, 3));
            Assert.IsFalse(StopRingRules.MarqueeLit(0, 1, 6, 3));
            Assert.IsTrue(StopRingRules.MarqueeLit(5, -1, 6, 3));
        }

        [Test]
        public void MarqueeStepIsTimeOverStepSeconds() {
            Assert.AreEqual(0, StopRingRules.MarqueeStep(0.07f, 0.08f));
            Assert.AreEqual(1, StopRingRules.MarqueeStep(0.08f, 0.08f));
            Assert.AreEqual(0, StopRingRules.MarqueeStep(5f, 0f));
        }

        // ---- 멈춤/풀림 ----

        private static List<StopCueEvent> Step(StopCueTracker tracker, int current) {
            var events = new List<StopCueEvent>();
            tracker.Update(current, events);
            return events;
        }

        [Test]
        public void StopThenSameTargetAgainReleases() {
            var tracker = new StopCueTracker();
            var stop = Step(tracker, 7);
            Assert.AreEqual(1, stop.Count);
            Assert.AreEqual(StopCueEventKind.Stopped, stop[0].Kind);
            Assert.AreEqual(7, stop[0].Id);
            Assert.AreEqual(0, Step(tracker, 7).Count);

            var release = Step(tracker, 0);
            Assert.AreEqual(1, release.Count);
            Assert.AreEqual(StopCueEventKind.Released, release[0].Kind);
            Assert.AreEqual(7, release[0].Id);
            Assert.IsFalse(tracker.IsActive(7));
        }

        [Test]
        public void SwitchingTargetsReleasesThePreviousOneAtOnce() {
            var tracker = new StopCueTracker();
            Step(tracker, 1);
            var swap = Step(tracker, 2);
            Assert.AreEqual(2, swap.Count);
            Assert.AreEqual(1, swap[0].Id);
            Assert.AreEqual(StopCueEventKind.Released, swap[0].Kind);
            Assert.AreEqual(2, swap[1].Id);
            Assert.AreEqual(StopCueEventKind.Stopped, swap[1].Kind);
            Assert.IsFalse(tracker.IsActive(1));
            Assert.IsTrue(tracker.IsActive(2));
        }

        [Test]
        public void DropCleansUpWithoutRelease() {
            var tracker = new StopCueTracker();
            Step(tracker, 2);

            var events = new List<StopCueEvent>();
            tracker.Drop(99, events);
            Assert.AreEqual(0, events.Count);
            tracker.Drop(2, events);
            Assert.AreEqual(1, events.Count);
            Assert.AreEqual(StopCueEventKind.Dropped, events[0].Kind);
            Assert.IsFalse(tracker.IsActive(2));
            Assert.AreEqual(0, Step(tracker, 0).Count);
        }

        // ---- 연출 곡선 ----

        [Test]
        public void FlashAndHitStopAreClampedToTheirLimits() {
            Assert.AreEqual(StopCueMotion.MaxFlashSeconds, StopCueMotion.FlashSeconds(1f));
            Assert.AreEqual(0.03f, StopCueMotion.FlashSeconds(0.03f), 1e-6f);
            Assert.AreEqual(0f, StopCueMotion.FlashSeconds(-1f));
            Assert.AreEqual(StopCueMotion.MaxHitStopSeconds, StopCueMotion.HitStopSeconds(0.5f));
            Assert.AreEqual(1f, StopCueMotion.Flash(0.01f, 0.05f));
            Assert.AreEqual(0f, StopCueMotion.Flash(0.05f, 0.05f));
            Assert.AreEqual(0f, StopCueMotion.Flash(0.01f, 0f));
        }

        [Test]
        public void RingRadiusGrowsInWholeCellsFromOne() {
            Assert.AreEqual(1, StopCueMotion.RingRadius(0f, 0.3f, 10));
            Assert.AreEqual(10, StopCueMotion.RingRadius(0.3f, 0.3f, 10));
            Assert.AreEqual(10, StopCueMotion.RingRadius(9f, 0.3f, 10));
            Assert.AreEqual(0, StopCueMotion.RingRadius(0.1f, 0.3f, 0));
            var previous = 0;
            for (var t = 0f; t <= 0.3f; t += 0.01f) {
                var r = StopCueMotion.RingRadius(t, 0.3f, 10);
                Assert.GreaterOrEqual(r, previous);
                previous = r;
            }
        }

        [Test]
        public void FadeIsInFourSteps() {
            Assert.AreEqual(1f, StopCueMotion.Fade(0f, 1f));
            Assert.AreEqual(0.75f, StopCueMotion.Fade(0.3f, 1f));
            Assert.AreEqual(0.25f, StopCueMotion.Fade(0.9f, 1f));
            Assert.AreEqual(0f, StopCueMotion.Fade(1f, 1f));
        }

        [Test]
        public void DebrisSpreadsInAllDirectionsOnWholeCells() {
            const int count = 12;
            var far = Enumerable.Range(0, count).Select(i => StopCueMotion.DebrisCell(i, count, 0.4f, 40f)).ToArray();
            Assert.IsTrue(far.Any(c => c.X > 5) && far.Any(c => c.X < -5) && far.Any(c => c.Y > 5) && far.Any(c => c.Y < -5));
            Assert.AreEqual(far.Length, far.Distinct().Count());
            Assert.AreEqual(default(PixelCell), StopCueMotion.DebrisCell(0, count, 0f, 40f));
            Assert.AreEqual(0, StopCueMotion.Scaled(12, 0f));
            Assert.AreEqual(6, StopCueMotion.Scaled(12, 0.5f));
            Assert.AreEqual(12, StopCueMotion.Scaled(12, 5f));
        }
    }
}

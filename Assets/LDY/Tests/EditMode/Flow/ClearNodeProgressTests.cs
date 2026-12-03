using System.Collections.Generic;
using LDY.Flow.Core;
using NUnit.Framework;

namespace LDY.Tests.Flow {
    public class ClearNodeProgressTests {
        private const float Total = 2.5f;
        private const int Cells = 5;

        private static float TravelStart(float total) => ClearNodeProgress.LeadSeconds(total);

        private static float TravelEnd(float total) => total - ClearNodeProgress.TailSeconds(total);

        [Test]
        public void StartsWithNothingFilledNextNodeOffAndTimeHidden() {
            var frame = ClearNodeProgress.At(0f, Total, Cells);

            Assert.AreEqual(0, frame.FilledCells);
            Assert.AreEqual(-1, frame.DotCell);
            Assert.IsFalse(frame.NextLit);
            Assert.IsFalse(frame.TimeShown);
            Assert.IsFalse(frame.Finished);
        }

        [Test]
        public void TimeAppearsWhenTheLeadEndsAndStaysAfterwards() {
            var lead = TravelStart(Total);

            Assert.IsFalse(ClearNodeProgress.At(lead - 0.01f, Total, Cells).TimeShown);
            Assert.IsTrue(ClearNodeProgress.At(lead + 0.01f, Total, Cells).TimeShown);
            Assert.IsTrue(ClearNodeProgress.At(Total - 0.01f, Total, Cells).TimeShown);
        }

        [TestCase(1.3f)]
        [TestCase(2.5f)]
        public void DotStepsOneCellAtATimeNeverGoesBackAndVisitsEveryCell(float total) {
            var lastFilled = 0;
            var seen = new HashSet<int>();
            for (var t = 0f; t < total; t += 0.005f) {
                var frame = ClearNodeProgress.At(t, total, Cells);
                Assert.GreaterOrEqual(frame.FilledCells, lastFilled);
                Assert.LessOrEqual(frame.FilledCells - lastFilled, 1);
                lastFilled = frame.FilledCells;
                if (frame.DotCell >= 0) seen.Add(frame.DotCell);
            }

            CollectionAssert.AreEquivalent(new[] { 0, 1, 2, 3, 4 }, seen);
        }

        [TestCase(1.3f)]
        [TestCase(2.5f)]
        public void EachCellLingersLongEnoughToRead(float total) {
            var perCell = (TravelEnd(total) - TravelStart(total)) / Cells;

            Assert.GreaterOrEqual(perCell, 0.12f);
        }

        [Test]
        public void LongerTotalGivesTheExtraTimeToTheTravel() {
            var shortTravel = TravelEnd(1.3f) - TravelStart(1.3f);
            var longTravel = TravelEnd(2.5f) - TravelStart(2.5f);

            Assert.Greater(longTravel, shortTravel);
            Assert.LessOrEqual(ClearNodeProgress.LeadSeconds(2.5f), ClearNodeProgress.MaxLeadSeconds);
            Assert.LessOrEqual(ClearNodeProgress.TailSeconds(2.5f), ClearNodeProgress.MaxTailSeconds);
        }

        [Test]
        public void NextNodeLightsOnlyAfterTheDotArrives() {
            var travelEnd = TravelEnd(Total);

            Assert.IsFalse(ClearNodeProgress.At(travelEnd - 0.02f, Total, Cells).NextLit);
            var arrived = ClearNodeProgress.At(travelEnd + 0.02f, Total, Cells);
            Assert.IsTrue(arrived.NextLit);
            Assert.AreEqual(Cells, arrived.FilledCells);
            Assert.AreEqual(-1, arrived.DotCell);
            Assert.IsFalse(arrived.Finished);
        }

        [Test]
        public void FinishesAtTotalWithEverythingLit() {
            var frame = ClearNodeProgress.At(Total, Total, Cells);

            Assert.IsTrue(frame.Finished);
            Assert.IsTrue(frame.NextLit);
            Assert.IsTrue(frame.TimeShown);
            Assert.AreEqual(Cells, frame.FilledCells);
        }

        [Test]
        public void ZeroDurationFinishesImmediately() {
            Assert.IsTrue(ClearNodeProgress.At(0f, 0f, Cells).Finished);
        }

        [Test]
        public void VeryShortTotalStillLeavesTimeForTheTravel() {
            var total = 0.4f;

            Assert.Greater(TravelEnd(total) - TravelStart(total), total * 0.35f);
        }

        [Test]
        public void NegativeElapsedBehavesLikeStart() {
            var frame = ClearNodeProgress.At(-1f, Total, Cells);

            Assert.AreEqual(0, frame.FilledCells);
            Assert.IsFalse(frame.Finished);
        }

        [Test]
        public void SkipIsIgnoredUntilArmed() {
            Assert.IsFalse(ClearNodeProgress.CanSkip(0.1f, 0.2f));
            Assert.IsTrue(ClearNodeProgress.CanSkip(0.2f, 0.2f));
            Assert.IsTrue(ClearNodeProgress.CanSkip(0f, 0f));
        }
    }
}

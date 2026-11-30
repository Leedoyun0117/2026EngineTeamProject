using LDY.Piston;
using NUnit.Framework;

namespace LDY.Tests {
    // 바닥 윗면 y=0, 머리 윗변 대기 높이 y=7.
    public sealed class PistonTravelTests {
        private const float Floor = 0f;
        private const float Rest = 7f;

        private static StopSurface FloorSurface => new StopSurface(Floor, StopKind.Floor);

        [Test]
        public void FloorOnly_StopsWhereHeadTouchesFloor() {
            var limit = PistonTravel.StrokeLimitTop(Floor, 2f);
            var end = PistonTravel.End(Rest, limit, FloorSurface, 2f);
            Assert.AreEqual(2f, end.EndTop, 1e-5f);
            Assert.IsFalse(end.OnStopper);
            Assert.AreEqual(5f, PistonTravel.MaxOffset(Rest, end), 1e-5f);
        }

        [Test]
        public void BoxBelow_StopsOnBoxTop_AndReportsStopper() {
            var limit = PistonTravel.StrokeLimitTop(Floor, 3f);
            var end = PistonTravel.End(Rest, limit, new StopSurface(1f, StopKind.Stopper), 3f);
            Assert.AreEqual(4f, end.EndTop, 1e-5f);
            Assert.IsTrue(end.OnStopper);
        }

        [Test]
        public void BoxRemoved_GoesBackToFloor() {
            var limit = PistonTravel.StrokeLimitTop(Floor, 3f);
            var onBox = PistonTravel.End(Rest, limit, new StopSurface(1f, StopKind.Stopper), 3f);
            var removed = PistonTravel.End(Rest, limit, FloorSurface, 3f);
            Assert.Greater(PistonTravel.MaxOffset(Rest, removed), PistonTravel.MaxOffset(Rest, onBox));
            Assert.AreEqual(3f, removed.EndTop, 1e-5f);
            Assert.IsFalse(removed.OnStopper);
        }

        [Test]
        public void NothingFound_UsesStrokeLimit() {
            var end = PistonTravel.End(Rest, 2f, null, 2f);
            Assert.AreEqual(2f, end.EndTop, 1e-5f);
        }

        [Test]
        public void ObstacleAboveRest_NeverMovesBelowZeroOffset() {
            var end = PistonTravel.End(Rest, 2f, new StopSurface(6.5f, StopKind.Stopper), 2f);
            Assert.AreEqual(Rest, end.EndTop, 1e-5f);
            Assert.AreEqual(0f, PistonTravel.MaxOffset(Rest, end));
        }

        [TestCase(2f, 0.5f, 1f)]
        [TestCase(1f, 0.5f, 0.5f)]
        [TestCase(3f, 0.5f, 1.5f)]
        [TestCase(2f, 1f, 0f)]
        public void Shrunk_LeavesGapOfLostHeight(float original, float scale, float expectedGap) {
            var limit = PistonTravel.StrokeLimitTop(Floor, original);
            var height = original * scale;
            var end = PistonTravel.End(Rest, limit, FloorSurface, height);
            Assert.AreEqual(expectedGap, PistonTravel.GapBelow(end.EndTop, height, Floor), 1e-5f);
        }

        [Test]
        public void Enlarged_StopsOnFloorWithoutGap() {
            var limit = PistonTravel.StrokeLimitTop(Floor, 2f);
            var end = PistonTravel.End(Rest, limit, FloorSurface, 3f);
            Assert.AreEqual(3f, end.EndTop, 1e-5f);
            Assert.AreEqual(0f, PistonTravel.GapBelow(end.EndTop, 3f, Floor), 1e-5f);
        }

        [Test]
        public void Shrunk_BoxLowerThanGap_DoesNotStopHead() {
            var limit = PistonTravel.StrokeLimitTop(Floor, 3f);
            var end = PistonTravel.End(Rest, limit, new StopSurface(1f, StopKind.Stopper), 1.5f);
            Assert.AreEqual(3f, end.EndTop, 1e-5f);
            Assert.IsFalse(end.OnStopper);
        }
    }
}

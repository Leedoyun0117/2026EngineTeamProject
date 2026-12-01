using LDY.Piston;
using NUnit.Framework;

namespace LDY.Tests {
    // Up 방향: 바닥 고정점에서 위로 찍는다. 바닥 윗면 y=0, 머리 아랫변(고정변) 대기 높이 y=1, 천장 아랫면 y=8.
    public sealed class PistonUpDirectionTests {
        private const PistonDirection Up = PistonDirection.Up;
        private const float Rest = 1f;
        private const float Ceiling = 8f;
        private const float Dt = 0.01f;
        private static readonly CrushTolerance Tolerance = new CrushTolerance(0.15f, 0.05f, 0.05f);

        private static StopSurface CeilingSurface => new StopSurface(Ceiling, StopKind.Floor);

        // ---- PistonCycle: 상승·하강 높이 ----

        [Test]
        public void Cycle_Up_RisesByStroke_ThenComesBackToRest() {
            var cycle = new PistonCycle(new PistonTiming(10f, 2f, 0.5f, 1f, 0f));
            var limit = PistonTravel.StrokeLimitBase(Ceiling, 3f, Up);
            var end = PistonTravel.End(Rest, limit, CeilingSurface, 3f, Up);
            var max = PistonTravel.MaxOffset(Rest, end, Up);
            Assert.AreEqual(4f, max, 1e-5f);   // 아랫변 1 → 5 (윗변 4 → 8)

            var highest = Rest;
            for (var i = 0; i < 100000 && cycle.Phase != PistonPhase.Rise; i++) {
                cycle.Tick(Dt, max, false);
                highest = System.Math.Max(highest, cycle.BaseAt(Rest, Up));
            }

            Assert.AreEqual(5f, highest, 1e-4f);
            Assert.AreEqual(5f, cycle.BaseAt(Rest, Up), 1e-4f);

            for (var i = 0; i < 100000 && cycle.Phase != PistonPhase.Idle; i++) cycle.Tick(Dt, max, false);
            Assert.AreEqual(Rest, cycle.BaseAt(Rest, Up), 1e-5f);
        }

        [Test]
        public void BaseAt_DownGoesDown_UpGoesUp() {
            Assert.AreEqual(4f, PistonCycle.BaseAt(7f, 3f, PistonDirection.Down), 1e-5f);
            Assert.AreEqual(10f, PistonCycle.BaseAt(7f, 3f, Up), 1e-5f);
            Assert.AreEqual(7f, PistonCycle.BaseAt(7f, -2f, Up), 1e-5f);
        }

        // ---- PistonTravel: 위쪽에서 멈춤 ----

        [Test]
        public void Travel_Up_CeilingOnly_StopsWhereHeadTopTouchesCeiling() {
            var limit = PistonTravel.StrokeLimitBase(Ceiling, 2f, Up);
            Assert.AreEqual(6f, limit, 1e-5f);
            var end = PistonTravel.End(Rest, limit, CeilingSurface, 2f, Up);
            Assert.AreEqual(6f, end.EndTop, 1e-5f);
            Assert.IsFalse(end.OnStopper);
            Assert.AreEqual(5f, PistonTravel.MaxOffset(Rest, end, Up), 1e-5f);
        }

        [Test]
        public void Travel_Up_BoxAbove_StopsUnderBoxBottom_AndReportsStopper() {
            var limit = PistonTravel.StrokeLimitBase(Ceiling, 2f, Up);
            var end = PistonTravel.End(Rest, limit, new StopSurface(5f, StopKind.Stopper), 2f, Up);
            Assert.AreEqual(3f, end.EndTop, 1e-5f);   // 윗변 5 = 상자 아랫면
            Assert.IsTrue(end.OnStopper);
            Assert.AreEqual(2f, PistonTravel.MaxOffset(Rest, end, Up), 1e-5f);
        }

        [Test]
        public void Travel_Up_BoxRemoved_GoesBackToCeiling() {
            var limit = PistonTravel.StrokeLimitBase(Ceiling, 2f, Up);
            var onBox = PistonTravel.End(Rest, limit, new StopSurface(5f, StopKind.Stopper), 2f, Up);
            var removed = PistonTravel.End(Rest, limit, CeilingSurface, 2f, Up);
            Assert.Greater(PistonTravel.MaxOffset(Rest, removed, Up), PistonTravel.MaxOffset(Rest, onBox, Up));
            Assert.IsFalse(removed.OnStopper);
        }

        [Test]
        public void Travel_Up_ObstacleBelowRest_NeverMovesDown() {
            var limit = PistonTravel.StrokeLimitBase(Ceiling, 2f, Up);
            var end = PistonTravel.End(Rest, limit, new StopSurface(2f, StopKind.Stopper), 2f, Up);
            Assert.AreEqual(Rest, end.EndTop, 1e-5f);
            Assert.AreEqual(0f, PistonTravel.MaxOffset(Rest, end, Up), 1e-5f);
        }

        // ---- 축소: 아랫변 고정 ----

        [Test]
        public void Shrunk_Up_BottomStaysAtRest_StopsAtOriginalStroke_LeavesGapAbove() {
            // 원래 높이 3으로 정한 끝(아랫변 5). 높이 1.5로 줄어도 아랫변 기준이라 대기·끝 높이는 같고, 위에 틈 1.5가 남는다.
            var limit = PistonTravel.StrokeLimitBase(Ceiling, 3f, Up);
            var full = PistonTravel.End(Rest, limit, CeilingSurface, 3f, Up);
            var shrunk = PistonTravel.End(Rest, limit, CeilingSurface, 1.5f, Up);
            Assert.AreEqual(5f, full.EndTop, 1e-5f);
            Assert.AreEqual(5f, shrunk.EndTop, 1e-5f);
            Assert.AreEqual(0f, PistonTravel.Gap(full.EndTop, 3f, Ceiling, Up), 1e-5f);
            Assert.AreEqual(1.5f, PistonTravel.Gap(shrunk.EndTop, 1.5f, Ceiling, Up), 1e-5f);
            Assert.AreEqual(Rest, PistonCycle.BaseAt(Rest, 0f, Up), 1e-5f);
        }

        [Test]
        public void Gap_Down_MatchesOldGapBelow() {
            Assert.AreEqual(PistonTravel.GapBelow(4f, 1.5f, 0f), PistonTravel.Gap(4f, 1.5f, 0f, PistonDirection.Down), 1e-5f);
        }

        // ---- CrushRule: 머리 위 ↔ 천장 사이 끼임 ----
        // 머리 x 0~2, 플레이어 폭 0.7·키 0.86. Up이면 머리 윗변(MaxY)이 찍는 면, support = 플레이어 위 천장 아랫면.

        private static Span HeadTop(float top) => new Span(0f, 2f, top - 2f, top);
        private static Span Player(float x, float feet) => new Span(x, x + 0.7f, feet, feet + 0.86f);

        [Test]
        public void Crush_Up_PinnedBetweenHeadAndCeiling_Dies() {
            // 천장 8, 플레이어 머리 8에 닿음(발 7.14), 머리 윗변이 7.3까지 올라옴 → 틈 0.7 < 0.81
            Assert.IsTrue(CrushRule.IsCrushed(true, HeadTop(7.3f), Player(0.6f, 7.14f), 8f, Tolerance, Up));
        }

        [Test]
        public void Crush_Up_PinnedUnderBox_Dies() {
            Assert.IsTrue(CrushRule.IsCrushed(true, HeadTop(4.3f), Player(0.6f, 4.14f), 5f, Tolerance, Up));
        }

        [Test]
        public void Crush_Up_GapTallerThanPlayer_Survives() {
            Assert.IsFalse(CrushRule.IsCrushed(true, HeadTop(7f), Player(0.6f, 7f), 8f, Tolerance, Up));
        }

        [Test]
        public void Crush_Up_PlayerBelowHead_Survives() {
            Assert.IsFalse(CrushRule.IsCrushed(true, HeadTop(7.3f), Player(0.6f, 1f), 8f, Tolerance, Up));
        }

        [Test]
        public void Crush_Up_SideOnly_Survives() {
            Assert.IsFalse(CrushRule.IsCrushed(true, HeadTop(7.3f), Player(1.9f, 7.14f), 8f, Tolerance, Up));
        }

        [Test]
        public void Crush_Up_GoingBackDown_Or_NoCeiling_Survives() {
            Assert.IsFalse(CrushRule.IsCrushed(false, HeadTop(7.3f), Player(0.6f, 7.14f), 8f, Tolerance, Up));
            Assert.IsFalse(CrushRule.IsCrushed(true, HeadTop(7.3f), Player(0.6f, 7.14f), null, Tolerance, Up));
        }

        [Test]
        public void Crush_Down_WithDirection_SameAsOldRule() {
            var head = new Span(0f, 2f, 0.7f, 2.7f);
            var player = Player(0.6f, 0f);
            Assert.AreEqual(CrushRule.IsCrushed(true, head, player, 0f, Tolerance),
                CrushRule.IsCrushed(true, head, player, 0f, Tolerance, PistonDirection.Down));
        }
    }
}

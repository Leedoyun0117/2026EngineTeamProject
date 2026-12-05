using System.Collections.Generic;
using System.Linq;
using LDY.StageFix.Core;
using NUnit.Framework;

namespace LDY.Tests.StageFix {
    public class GlassChainPlannerTests {
        private static List<CellPos> Row(params float[] xs) => xs.Select(x => new CellPos(x, 0.5f)).ToList();

        [Test]
        public void ConnectedRow_BreaksNearestFirstWithPerCellInterval() {
            var cells = Row(6.5f, 7.5f, 8.5f, 9.5f, 10.5f);
            var steps = GlassChainPlanner.Plan(cells, 2, 1f, 0.25f, 0.04f);

            Assert.AreEqual(4, steps.Count);
            CollectionAssert.AreEqual(new[] { 1, 3, 0, 4 }, steps.Select(s => s.Index).ToArray());
            CollectionAssert.AreEqual(new[] { 1, 1, 2, 2 }, steps.Select(s => s.Hops).ToArray());
            Assert.AreEqual(0.04f, steps[0].Delay, 1e-5f);
            Assert.AreEqual(0.08f, steps[3].Delay, 1e-5f);
        }

        [Test]
        public void GapOfOneCell_StopsTheChain() {
            var cells = Row(6.5f, 7.5f, 9.5f, 10.5f);
            var steps = GlassChainPlanner.Plan(cells, 0, 1f, 0.25f, 0.04f);

            CollectionAssert.AreEqual(new[] { 1 }, steps.Select(s => s.Index).ToArray());
        }

        [Test]
        public void OtherRow_IsNotConnected() {
            var cells = new List<CellPos> { new CellPos(6.5f, 0.5f), new CellPos(7.5f, 0.5f), new CellPos(7.5f, 1.5f) };
            var steps = GlassChainPlanner.Plan(cells, 0, 1f, 0.25f, 0.04f);

            CollectionAssert.AreEqual(new[] { 1 }, steps.Select(s => s.Index).ToArray());
        }

        [Test]
        public void LoneCellOrBadIndex_ReturnsNothing() {
            Assert.IsEmpty(GlassChainPlanner.Plan(Row(1.5f), 0, 1f, 0.25f, 0.04f));
            Assert.IsEmpty(GlassChainPlanner.Plan(Row(1.5f, 2.5f), 5, 1f, 0.25f, 0.04f));
            Assert.IsEmpty(GlassChainPlanner.Plan(null, 0, 1f, 0.25f, 0.04f));
        }
    }

    public class PauseSignalGateTests {
        [Test]
        public void HeldBeforeSignal_WallStaysWhileSignalComes() {
            var gate = new PauseSignalGate();
            Assert.IsTrue(gate.Visible);
            gate.Hold();
            gate.SetSignal(true);

            Assert.IsTrue(gate.Visible);
            Assert.IsTrue(gate.PendingClose);
        }

        [Test]
        public void ReleaseAfterSignal_HidesAtThatMoment() {
            var gate = new PauseSignalGate();
            gate.Hold();
            gate.SetSignal(true);

            Assert.IsTrue(gate.Release());
            Assert.IsFalse(gate.Visible);
        }

        [Test]
        public void ReleaseWithoutSignal_KeepsTheWall() {
            var gate = new PauseSignalGate();
            gate.Hold();

            Assert.IsFalse(gate.Release());
            Assert.IsTrue(gate.Visible);
        }

        [Test]
        public void NoPause_SignalHidesImmediately() {
            var gate = new PauseSignalGate();
            gate.SetSignal(true);
            Assert.IsFalse(gate.Visible);
        }

        [Test]
        public void HoldAfterSignal_RemembersAlreadyHidden() {
            var gate = new PauseSignalGate();
            gate.SetSignal(true);
            gate.Hold();
            Assert.IsFalse(gate.Visible);
            Assert.IsFalse(gate.Release());
        }
    }

    public class ScaleRestoreTests {
        [Test]
        public void Ease_IsMonotonicAndClamped() {
            Assert.AreEqual(0f, ScaleRestore.Ease(-1f));
            Assert.AreEqual(1f, ScaleRestore.Ease(2f));
            Assert.AreEqual(0.5f, ScaleRestore.Ease(0.5f), 1e-5f);
            Assert.Less(ScaleRestore.Ease(0.2f), ScaleRestore.Ease(0.6f));
        }

        [Test]
        public void Progress_ReachesOneAtDuration() {
            Assert.AreEqual(1f, ScaleRestore.Progress(0.15f, ScaleRestore.DefaultDuration), 1e-5f);
            Assert.AreEqual(1f, ScaleRestore.Progress(0f, 0f));
        }

        [Test]
        public void OverlapCheckOnlyWhenGrowing() {
            Assert.IsTrue(ScaleRestore.NeedsOverlapCheck(0.5f, 1f));
            Assert.IsFalse(ScaleRestore.NeedsOverlapCheck(1.5f, 1f));
        }

        [Test]
        public void PushOut_FreeSpot_NoMove() {
            Assert.IsTrue(PushOutSearch.TryFind(1f, 0.05f, (x, y) => false, out var dx, out var dy));
            Assert.AreEqual(0f, dx);
            Assert.AreEqual(0f, dy);
        }

        [Test]
        public void PushOut_FloorBelow_PushesUp() {
            // y < 0.1 이면 바닥에 낀다.
            Assert.IsTrue(PushOutSearch.TryFind(1f, 0.05f, (x, y) => y < 0.1f, out var dx, out var dy));
            Assert.AreEqual(0f, dx, 1e-5f);
            Assert.GreaterOrEqual(dy, 0.1f);
            Assert.Less(dy, 0.16f);
        }

        [Test]
        public void PushOut_NoRoom_ReturnsFalse() {
            Assert.IsFalse(PushOutSearch.TryFind(0.5f, 0.05f, (x, y) => true, out _, out _));
        }

        [Test]
        public void Ledger_TracksEveryChangedObjectOnce() {
            var ledger = new ScaleChangeLedger<string>();
            ledger.Mark("a");
            ledger.Mark("b");
            ledger.Mark("a");
            Assert.AreEqual(2, ledger.Count);
            ledger.Clear("a");
            CollectionAssert.AreEqual(new[] { "b" }, ledger.Snapshot());
        }
    }

    public class PlatformRangeCalcTests {
        // 열 12: 바닥 y=-1..0 은 비어 있지 않음(고체 y=0 아래), 천장은 y=9.
        private static bool Solid(int x, int y) => x == 12 && (y <= 0 || y == 9);

        [Test]
        public void Vertical_StopsJustBeforeCeilingAndFloor() {
            var range = PlatformRangeCalc.Compute(true, 12.5f, 5.375f, 0.5f, 0.125f, Solid, -5, 20);

            Assert.AreEqual(1f + 0.125f + PlatformRangeCalc.Margin, range.Min, 1e-4f);
            Assert.AreEqual(9f - 0.125f - PlatformRangeCalc.Margin, range.Max, 1e-4f);
            Assert.IsTrue(range.Valid);
        }

        [Test]
        public void Vertical_NoTerrain_ClampsToMapEdge() {
            var range = PlatformRangeCalc.Compute(true, 3.5f, 5.375f, 0.5f, 0.125f, (x, y) => false, 0, 12);

            Assert.AreEqual(13f - 0.125f - PlatformRangeCalc.Margin, range.Max, 1e-4f);
            Assert.AreEqual(0f + 0.125f + PlatformRangeCalc.Margin, range.Min, 1e-4f);
        }

        [Test]
        public void Horizontal_UsesRowAndStopsBeforeWall() {
            bool Wall(int x, int y) => y == 2 && (x == 3 || x == 14);
            var range = PlatformRangeCalc.Compute(false, 8.5f, 2.5f, 0.5f, 0.125f, Wall, 0, 30);

            Assert.AreEqual(4f + 0.5f + PlatformRangeCalc.Margin, range.Min, 1e-4f);
            Assert.AreEqual(14f - 0.5f - PlatformRangeCalc.Margin, range.Max, 1e-4f);
        }

        [Test]
        public void ShouldReverse_OnlyWhenHeadingOutwardAtTheEnd() {
            Assert.IsTrue(PlatformRangeCalc.ShouldReverse(8.9f, 1f, 1f, 8.9f));
            Assert.IsFalse(PlatformRangeCalc.ShouldReverse(8.9f, -1f, 1f, 8.9f));
            Assert.IsTrue(PlatformRangeCalc.ShouldReverse(1f, -1f, 1f, 8.9f));
            Assert.IsFalse(PlatformRangeCalc.ShouldReverse(5f, 1f, 1f, 8.9f));
        }

        [Test]
        public void NeedsFix_WhenMissingOrWiderThanTerrain() {
            var computed = new AxisRange(1f, 9f);
            Assert.IsTrue(PlatformRangeCalc.NeedsFix(false, 0f, 0f, computed));
            Assert.IsTrue(PlatformRangeCalc.NeedsFix(true, 1f, 40f, computed));
            Assert.IsFalse(PlatformRangeCalc.NeedsFix(true, 1f, 9f, computed));
        }

        [Test]
        public void PauseResume_KeepsPositionAndDirection() {
            // 정지 중에는 위치가 안 변하므로 끝에 닿은 판정이 새로 생기지 않는다. 풀린 뒤 같은 방향으로 이어간다.
            var position = 5f;
            var direction = 1f;
            for (var i = 0; i < 10; i++)
                Assert.IsFalse(PlatformRangeCalc.ShouldReverse(position, direction, 1f, 8.9f));
            position = 8.95f;
            Assert.IsTrue(PlatformRangeCalc.ShouldReverse(position, direction, 1f, 8.9f));
        }
    }

    public class OpacityBlockStateTests {
        [Test]
        public void Hide_FadesOverPointThreeSecondsThenGhost() {
            var state = new OpacityBlockState();
            Assert.IsTrue(state.BlocksMovement);
            Assert.AreEqual(ToggleResult.Hiding, state.Toggle(false));
            Assert.IsFalse(state.BlocksMovement);
            Assert.IsFalse(state.Tick(0.15f));
            Assert.AreEqual(0.5f, state.Alpha, 1e-4f);
            Assert.IsTrue(state.Tick(0.2f));
            Assert.AreEqual(OpacityPhase.Ghost, state.Phase);
            Assert.AreEqual(0f, state.Alpha);
            Assert.IsTrue(state.ShowsOutline);
        }

        [Test]
        public void Show_BlocksAgainAndFadesIn() {
            var state = new OpacityBlockState(0.3f, true);
            Assert.AreEqual(ToggleResult.Showing, state.Toggle(false));
            Assert.IsTrue(state.BlocksMovement);
            state.Tick(0.3f);
            Assert.AreEqual(OpacityPhase.Solid, state.Phase);
            Assert.AreEqual(1f, state.Alpha);
        }

        [Test]
        public void Show_WhenOverlapped_IsRejectedAndStaysGhost() {
            var state = new OpacityBlockState(0.3f, true);
            Assert.AreEqual(ToggleResult.Rejected, state.Toggle(true));
            Assert.AreEqual(OpacityPhase.Ghost, state.Phase);
            Assert.IsFalse(state.BlocksMovement);
        }

        [Test]
        public void Toggle_MidFade_ReversesFromCurrentAlpha() {
            var state = new OpacityBlockState();
            state.Toggle(false);
            state.Tick(0.15f);
            Assert.AreEqual(ToggleResult.Showing, state.Toggle(false));
            Assert.AreEqual(0.5f, state.Alpha, 1e-4f);
            state.Tick(0.15f);
            Assert.AreEqual(1f, state.Alpha, 1e-4f);
        }

        [Test]
        public void EachBlockKeepsItsOwnState() {
            var a = new OpacityBlockState();
            var b = new OpacityBlockState();
            a.Toggle(false);
            a.Tick(1f);
            Assert.AreEqual(OpacityPhase.Ghost, a.Phase);
            Assert.AreEqual(OpacityPhase.Solid, b.Phase);
        }

        [Test]
        public void Overlap_RestingOnTopIsNotOverlap_PlayerInsideIs() {
            var block = new RectF(5.5f, 5.5f, 1f, 1f);
            var standingOnTop = new RectF(5.5f, 6.5f, 0.8f, 1f);
            var inside = new RectF(5.6f, 5.6f, 0.8f, 1f);

            Assert.IsFalse(OpacityOverlap.Intersects(block, standingOnTop, OpacityOverlap.RestShrink));
            Assert.IsTrue(OpacityOverlap.Intersects(block, inside, OpacityOverlap.RestShrink));
            Assert.IsTrue(OpacityOverlap.AnyOverlap(new[] { block }, new[] { standingOnTop, inside }, OpacityOverlap.RestShrink));
        }

        [Test]
        public void Grouping_JoinsEdgeNeighboursOnly() {
            var rects = new List<RectF> {
                new RectF(13.5f, 1.5f, 1f, 1f), new RectF(13.5f, 2.5f, 1f, 1f), new RectF(13.5f, 3.5f, 1f, 1f), // 세로 3칸
                new RectF(14.5f, 4.5f, 1f, 1f), // 대각선: 따로
                new RectF(2.5f, 15.5f, 1f, 1f), new RectF(2.5f, 16.5f, 1f, 1f), new RectF(3.5f, 16.5f, 1f, 1f)
            };
            var ids = OpacityGrouping.Group(rects, 0.05f);

            Assert.AreEqual(ids[0], ids[1]);
            Assert.AreEqual(ids[1], ids[2]);
            Assert.AreNotEqual(ids[2], ids[3]);
            Assert.AreEqual(ids[4], ids[5]);
            Assert.AreEqual(ids[5], ids[6]);
            Assert.AreNotEqual(ids[0], ids[4]);
        }

        [Test]
        public void Grouping_FullSliceStillTouchesNeighbourCells() {
            var merged = new RectF(5f, 2f, 3f, 1f);
            var next = new RectF(7f, 2f, 1f, 1f);
            Assert.IsTrue(OpacityGrouping.Touches(merged, next, 0.05f));
        }
    }

    public class BulletLifeRuleTests {
        [Test]
        public void HitsSolidsOnly() {
            Assert.IsTrue(BulletLifeRule.DestroysOnHit(false, false, false));
            Assert.IsFalse(BulletLifeRule.DestroysOnHit(true, false, false));
            Assert.IsFalse(BulletLifeRule.DestroysOnHit(false, true, false));
            Assert.IsFalse(BulletLifeRule.DestroysOnHit(false, false, true));
        }

        [Test]
        public void SpawnedOffScreen_IsNotDespawnedUntilItHasBeenSeen() {
            Assert.IsFalse(BulletLifeRule.ShouldDespawn(false, false, 1f, BulletLifeRule.DefaultMaxAge));
            Assert.IsTrue(BulletLifeRule.ShouldDespawn(true, false, 2f, BulletLifeRule.DefaultMaxAge));
            Assert.IsFalse(BulletLifeRule.ShouldDespawn(true, true, 2f, BulletLifeRule.DefaultMaxAge));
        }

        [Test]
        public void TooOld_IsDespawned() {
            Assert.IsTrue(BulletLifeRule.ShouldDespawn(false, false, 25f, BulletLifeRule.DefaultMaxAge));
        }
    }
}

namespace LDY.Tests.StageFix {
    public class OpacityGroupSelectionTests {
        // 1-5 ghost_group_1 모양: ㄷ자를 뒤집은 5칸 + 대각선으로만 닿는 칸.
        private static List<RectF> Cells(params (float x, float y)[] cells) => cells.Select(c => new RectF(c.x, c.y, 1f, 1f)).ToList();

        [Test]
        public void ArcOfFive_IsOneGroup_DiagonalIsNot() {
            var rects = Cells((2.5f, 15.5f), (2.5f, 16.5f), (3.5f, 16.5f), (4.5f, 16.5f), (4.5f, 15.5f), (5.5f, 14.5f));
            var ids = OpacityGrouping.Group(rects, 0.05f);

            Assert.AreEqual(1, ids.Take(5).Distinct().Count());
            Assert.AreNotEqual(ids[0], ids[5]);
        }

        [Test]
        public void GroupOverlap_AnyCellWithPlayerRejectsWholeGroup() {
            var rects = Cells((13.5f, 1.5f), (13.5f, 2.5f), (13.5f, 3.5f));
            var playerInThirdCell = new RectF(13.5f, 3.6f, 0.8f, 1f);
            var playerOnTop = new RectF(13.5f, 5f, 0.8f, 1f);

            Assert.IsTrue(OpacityOverlap.AnyOverlap(rects, new[] { playerInThirdCell }, OpacityOverlap.RestShrink));
            Assert.IsFalse(OpacityOverlap.AnyOverlap(rects, new[] { playerOnTop }, OpacityOverlap.RestShrink));
        }

        [Test]
        public void Dedupe_KeepsOneTargetPerGroupInDistanceOrder() {
            // 거리순: 묶음0, 묶음0, 낱개(-1), 묶음1, 묶음0
            var kept = GroupDedupe.Pick(new[] { 0, 0, -1, 1, 0 }, -1);
            CollectionAssert.AreEqual(new[] { 0, 2, 3 }, kept);
        }

        [Test]
        public void Dedupe_PrefersTheAlreadySelectedCell() {
            var kept = GroupDedupe.Pick(new[] { 0, 0, 0 }, 2);
            CollectionAssert.AreEqual(new[] { 2 }, kept);
        }
    }

    public class PlatformHoleRangeTests {
        // 열 12가 발판 길. 위층 바닥은 y=8,9 줄이고 x=11, x=13 에 있으며 x=12 는 구멍. 맨 아래 바닥 y<=0.
        private static bool Solid(int x, int y) => y <= 0 || ((x == 11 || x == 13) && (y == 8 || y == 9));

        [Test]
        public void HoleAbove_StopsWherePlatformTopMeetsFloorTop() {
            var range = PlatformRangeCalc.ComputeVertical(12.5f, 5.375f, 0.5f, 0.125f, Solid, -2, 30, 2, out var hole, out var top);

            Assert.IsTrue(hole);
            Assert.AreEqual(10f, top, 1e-4f);
            Assert.AreEqual(10f - 0.125f, range.Max, 1e-4f); // 발판 윗면 y = 10 = 위층 바닥 윗면
            Assert.AreEqual(1f + 0.125f + PlatformRangeCalc.Margin, range.Min, 1e-4f);
        }

        [Test]
        public void NoHole_FallsBackToFirstSolid() {
            bool Ceiling(int x, int y) => y <= 0 || (x == 12 && y == 9);
            var range = PlatformRangeCalc.ComputeVertical(12.5f, 5.375f, 0.5f, 0.125f, Ceiling, -2, 30, 2, out var hole, out _);

            Assert.IsFalse(hole);
            Assert.AreEqual(9f - 0.125f - PlatformRangeCalc.Margin, range.Max, 1e-4f);
        }

        [Test]
        public void SideWallsThatNeverEnd_AreNotAFloor() {
            bool Shaft(int x, int y) => y <= 0 || x == 11 || x == 13;
            var range = PlatformRangeCalc.ComputeVertical(12.5f, 5.375f, 0.5f, 0.125f, Shaft, -2, 20, 2, out var hole, out _);

            Assert.IsFalse(hole);
            Assert.AreEqual(21f - 0.125f - PlatformRangeCalc.Margin, range.Max, 1e-4f);
        }
    }
}

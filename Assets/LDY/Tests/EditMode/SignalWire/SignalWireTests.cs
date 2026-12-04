using System.Collections.Generic;
using System.Linq;
using LDY.SignalWire.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public class SignalWireTests {
        // 문자열 지도: '#'=지형, '.'=빈 칸. 첫 줄이 가장 위쪽 y.
        private sealed class MapGrid : IWireGrid {
            private readonly string[] _rows;
            public MapGrid(params string[] rows) => _rows = rows;
            public bool IsGround(int x, int y) {
                var row = _rows.Length - 1 - y;
                if (row < 0 || row >= _rows.Length || x < 0 || x >= _rows[row].Length) return false;
                return _rows[row][x] == '#';
            }
        }

        private static readonly WireRouteCosts Costs = WireRouteCosts.Default;

        private static List<WireCell> Route(IWireGrid grid, WireCell start, int x0, int y0, int x1, int y1, ISet<WireCell> reuse = null) =>
            GridRouter.Find(grid, start, x0, y0, x1, y1, Costs, reuse);

        private static int Turns(IReadOnlyList<WireCell> cells) {
            var turns = 0;
            for (var i = 2; i < cells.Count; i++)
                if ((cells[i].X - cells[i - 1].X) != (cells[i - 1].X - cells[i - 2].X)
                    || (cells[i].Y - cells[i - 1].Y) != (cells[i - 1].Y - cells[i - 2].Y))
                    turns++;
            return turns;
        }

        [Test]
        public void Router_PrefersGroundOverAir() {
            // 지형 띠(y=0)를 따라 가는 편이 빈 공간(y=2)을 가로지르는 것보다 싸다.
            var grid = new MapGrid(
                "..............",
                "..............",
                "..............",
                "##############");
            var path = Route(grid, new WireCell(0, 0), 9, 2, 9, 2);
            Assert.IsNotNull(path);
            Assert.IsTrue(path.Take(path.Count - 1).All(c => grid.IsGround(c.X, c.Y)), "끝 직전까지 지형 속으로만 간다: " + string.Join(" ", path));
        }

        [Test]
        public void CellCost_StandingSurfaceCellIsMoreExpensiveThanOtherAir() {
            var grid = new MapGrid(
                "....",
                "....",
                "####");
            var surface = GridRouter.CellCost(grid, 1, 1, Costs);
            var higher = GridRouter.CellCost(grid, 1, 2, Costs);
            var ground = GridRouter.CellCost(grid, 1, 0, Costs);
            Assert.Greater(surface, higher);
            Assert.Greater(higher, ground);
            Assert.AreEqual(Costs.Ground, ground);
            Assert.AreEqual(Costs.Air, higher);
        }

        [Test]
        public void Router_TurnPenalty_GivesLongStraightRuns() {
            var grid = new MapGrid(
                "..........",
                "..........",
                "..........",
                "..........");
            var path = Route(grid, new WireCell(0, 0), 8, 3, 9, 3);
            Assert.IsNotNull(path);
            Assert.LessOrEqual(Turns(path), 1, "계단식이 아니라 ㄱ자 하나");
        }

        [Test]
        public void Router_GoalIsCellBesideTarget_NeverInside() {
            var grid = new MapGrid("..........", "..........", "..........");
            var path = Route(grid, new WireCell(0, 0), 5, 1, 6, 1);
            var end = path.Last();
            Assert.IsFalse(end.X >= 5 && end.X <= 6 && end.Y == 1);
            Assert.IsTrue((end.X == 4 && end.Y == 1) || (end.X == 7 && end.Y == 1) || (end.Y == 0 && end.X >= 5 && end.X <= 6) || (end.Y == 2 && end.X >= 5 && end.X <= 6));
            Assert.IsFalse(path.Any(c => c.X >= 5 && c.X <= 6 && c.Y == 1), "대상 안을 지나지 않는다");
        }

        [Test]
        public void Router_StartAlreadyBesideTarget_ReturnsStartOnly() {
            var path = Route(new MapGrid("....."), new WireCell(2, 0), 3, 0, 3, 0);
            Assert.AreEqual(1, path.Count);
        }

        [Test]
        public void Router_ReuseDiscount_FollowsExistingPath() {
            var grid = new MapGrid("..........", "..........", "..........", "..........");
            var first = Route(grid, new WireCell(0, 0), 9, 3, 9, 3);
            var reuse = new HashSet<WireCell>(first);
            var second = Route(grid, new WireCell(0, 1), 9, 3, 9, 3, reuse);
            Assert.IsNotNull(second);
            Assert.IsTrue(second.Any(c => reuse.Contains(c)), "기존 경로 칸을 이어 쓴다");
        }

        [Test]
        public void Lattice_LineOffsetFromDepth() {
            var lattice = new WireLattice(40, 0.45f);
            Assert.AreEqual(22, lattice.LineOffsetY);
            var cell = new WireCell(3, 2);
            Assert.AreEqual(140, lattice.CenterX(cell));
            Assert.AreEqual(102, lattice.CenterY(cell));
            Assert.AreEqual(120, lattice.TopY(cell));
        }

        private static NetLinkInput Link(int id, int source, int[] targets, params WireCell[] cells) =>
            new NetLinkInput { Id = id, SourceKey = source, TargetKeys = targets, Cells = cells };

        private static WireCell[] Line(int x0, int x1, int y) {
            var list = new List<WireCell>();
            var step = x1 >= x0 ? 1 : -1;
            for (var x = x0; x != x1 + step; x += step) list.Add(new WireCell(x, y));
            return list.ToArray();
        }

        [Test]
        public void Network_SameSourceOverlap_MergesIntoOneRun_WithBranchNode() {
            var grid = new MapGrid("..........", "##########");
            var a = Link(0, 1, new[] { 10 }, Line(0, 4, 0));
            var b = Link(1, 1, new[] { 11 }, Line(0, 2, 0).Concat(new[] { new WireCell(2, 1), new WireCell(2, 2) }).ToArray());
            var net = WireNetwork.Build(new[] { a, b }, grid);
            Assert.IsTrue(net.Nodes.Any(n => n.Branch && n.Cell.Equals(new WireCell(2, 0))), "갈라지는 곳에 노드");
            var shared = net.Runs.Where(r => r.Owners.Count == 2).ToList();
            Assert.AreEqual(1, shared.Count, "겹친 구간은 한 줄");
            Assert.AreEqual(2, shared[0].Steps);
        }

        [Test]
        public void Network_UnrelatedLinks_StayApart() {
            var grid = new MapGrid("..........");
            var a = Link(0, 1, new[] { 10 }, Line(0, 4, 0));
            var b = Link(1, 2, new[] { 11 }, Line(2, 6, 0));
            var net = WireNetwork.Build(new[] { a, b }, grid);
            Assert.AreEqual(2, net.Runs.Count);
            Assert.IsTrue(net.Runs.All(r => r.Owners.Count == 1));
        }

        [Test]
        public void Network_SameTargetDifferentSources_Merges() {
            var grid = new MapGrid("..........");
            var a = Link(0, 1, new[] { 10 }, Line(0, 5, 0));
            var b = Link(1, 2, new[] { 10 }, Line(9, 3, 0));
            var net = WireNetwork.Build(new[] { a, b }, grid);
            Assert.IsTrue(net.Runs.Any(r => r.Owners.Count == 2), "같은 대상으로 가는 두 경로의 겹친 구간은 한 줄");
        }

        [Test]
        public void Network_AirRunDetected_AndSplitAtGroundBoundary() {
            var grid = new MapGrid("..........", "###....###");
            var link = Link(0, 1, new[] { 10 }, Line(0, 9, 1).Select(c => new WireCell(c.X, 0)).ToArray());
            var net = WireNetwork.Build(new[] { link }, grid);
            Assert.AreEqual(3, net.Runs.Count, "지형-공중-지형으로 나뉜다");
            Assert.AreEqual(1, net.Runs.Count(r => r.Air));
        }

        [Test]
        public void Network_TurnMakesNode_NotOnStraight() {
            var grid = new MapGrid("..........");
            var link = Link(0, 1, new[] { 10 }, new WireCell(0, 0), new WireCell(1, 0), new WireCell(2, 0), new WireCell(2, 1), new WireCell(2, 2));
            var net = WireNetwork.Build(new[] { link }, grid);
            Assert.AreEqual(1, net.Nodes.Count);
            Assert.AreEqual(new WireCell(2, 0), net.Nodes[0].Cell);
            Assert.IsFalse(net.Nodes[0].Branch);
        }

        [Test]
        public void Network_RunFraction_FollowsLinkDirection() {
            var grid = new MapGrid("..........");
            var link = Link(0, 1, new[] { 10 }, Line(0, 4, 0));
            var net = WireNetwork.Build(new[] { link }, grid);
            var run = net.Runs[0];
            var owner = run.Owners[0];
            Assert.AreEqual(0.5f, WireNetwork.RunFraction(run, owner, 2f, out var fromFirst), 1e-4f);
            Assert.IsTrue(fromFirst);
            Assert.AreEqual(1f, WireNetwork.RunFraction(run, owner, 99f, out _), 1e-4f);
            Assert.AreEqual(0f, WireNetwork.RunFraction(run, owner, 0f, out _), 1e-4f);
        }

        [Test]
        public void Network_ReversedOwner_FillsFromTheFarEnd() {
            var grid = new MapGrid("..........");
            var a = Link(0, 1, new[] { 10 }, Line(0, 4, 0));
            var b = Link(1, 1, new[] { 11 }, Line(4, 0, 0));
            var net = WireNetwork.Build(new[] { a, b }, grid);
            var run = net.Runs.Single();
            var back = run.Owners.Single(o => o.LinkId == 1);
            Assert.IsFalse(back.Forward);
            Assert.AreEqual(0.25f, WireNetwork.RunFraction(run, back, 1f, out var fromFirst), 1e-4f);
            Assert.AreEqual(back.Forward, fromFirst);
        }

        [Test]
        public void Network_NodeReached_WhenFillPassesIt() {
            var grid = new MapGrid("..........");
            var link = Link(0, 1, new[] { 10 }, new WireCell(0, 0), new WireCell(1, 0), new WireCell(1, 1));
            var node = WireNetwork.Build(new[] { link }, grid).Nodes.Single();
            Assert.IsFalse(WireNetwork.NodeReached(node, 0, 0.5f));
            Assert.IsTrue(WireNetwork.NodeReached(node, 0, 1f));
        }

        [Test]
        public void FlowFill_FillsThenDrains() {
            var f = new FlowFill(0.4f);
            Assert.AreEqual(WirePhase.Dim, f.Phase);
            f.Tick(0.2f, true);
            Assert.AreEqual(0.5f, f.Progress, 1e-4f);
            Assert.AreEqual(WirePhase.Travel, f.Phase);
            f.Tick(0.3f, true);
            Assert.AreEqual(WirePhase.Lit, f.Phase);
            f.Tick(0.2f, false);
            Assert.AreEqual(0.5f, f.Progress, 1e-4f);
            f.Tick(1f, false);
            Assert.AreEqual(WirePhase.Dim, f.Phase);
        }

        [Test]
        public void FlowFill_ZeroSeconds_Jumps() {
            var f = new FlowFill(0f);
            f.Tick(0f, true);
            Assert.AreEqual(WirePhase.Lit, f.Phase);
            f.Tick(0f, false);
            Assert.AreEqual(WirePhase.Dim, f.Phase);
        }

        [Test]
        public void Clusters_MergesNearBoxes_KeepsFarOnes() {
            var boxes = new List<WireBox> { new WireBox(0, 0, 1, 1), new WireBox(1.5f, 0, 2.5f, 1), new WireBox(20, 20, 21, 21) };
            var merged = WireClusters.Merge(boxes, 1.0f);
            Assert.AreEqual(2, merged.Count);
            Assert.AreEqual(2.5f, merged[0].MaxX, 1e-4f);
        }

        [Test]
        public void Box_ClosestBoundaryPoint_ClampsOutside() {
            var p = new WireBox(10, 5, 12, 8).ClosestBoundaryPoint(new WirePoint(11, 0));
            Assert.AreEqual(11f, p.X, 1e-4f);
            Assert.AreEqual(5f, p.Y, 1e-4f);
        }

        [Test]
        public void Exclusions_RealFakeBlocks_OnlyInListedStages() {
            var rules = WireExclusions.Default;
            Assert.IsTrue(WireExclusions.IsExcluded(rules, "3-1", "NormalButton", new[] { WireKinds.RealBlock }, out var reason));
            Assert.IsNotEmpty(reason);
            Assert.IsTrue(WireExclusions.IsExcluded(rules, "3-4", "BoxButton", new[] { WireKinds.FakeBlock }, out _));
            Assert.IsFalse(WireExclusions.IsExcluded(rules, "3-2", "BoxButton", new[] { WireKinds.FakeBlock }, out _));
        }

        [Test]
        public void Exclusions_DarkOnlyBlock_EveryStage() =>
            Assert.IsTrue(WireExclusions.IsExcluded(WireExclusions.Default, "3-3", "NormalButton", new[] { "Door", WireKinds.DarkOnlyBlock }, out _));

        [Test]
        public void Exclusions_PlainDoor_IsDrawn() =>
            Assert.IsFalse(WireExclusions.IsExcluded(WireExclusions.Default, "3-1", "NormalButton", new[] { "Door" }, out _));

        [Test]
        public void Palette_CyclesFourPairs() {
            Assert.AreEqual(4, WirePalette.Pairs.Length);
            Assert.AreEqual(WirePalette.Pick(1).Lit, WirePalette.Pick(5).Lit);
        }

        [Test]
        public void Style_ClampsBadValues() {
            var s = new WireStyle(0, 3, -1f, -2f, 0.45f, WireRouteCosts.Default);
            Assert.AreEqual(40, s.PixelsPerUnit);
            Assert.AreEqual(2, s.ThicknessPx);
            Assert.AreEqual(0f, s.TravelSeconds);
        }

        private static readonly Dictionary<int, RelayTargets> Relays = new Dictionary<int, RelayTargets> {
            { 100, new RelayTargets(new[] { 1, 2 }, new[] { 3 }) },
            { 101, new RelayTargets(new[] { 100 }, new[] { 4 }) },
        };

        [Test]
        public void Expander_RelayBecomesItsGroups_NotItself() {
            var r = WireTargetExpander.Expand(new[] { 100 }, Relays, null, out var relays, out _);
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, r);
            Assert.AreEqual(1, relays);
        }

        [Test]
        public void Expander_DoorAndRelayBothPointAtGroup_DrawnOnce() {
            var r = WireTargetExpander.Expand(new[] { 1, 100, 3 }, Relays, null, out _, out _);
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, r);
        }

        [Test]
        public void Expander_NestedRelay_ExpandsOnce() {
            var r = WireTargetExpander.Expand(new[] { 101, 100 }, Relays, null, out var relays, out _);
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 4 }, r);
            Assert.AreEqual(2, relays);
        }

        [Test]
        public void Expander_BlockedDoors_AreRemoved_EvenInsideRelay() {
            var r = WireTargetExpander.Expand(new[] { 100, 9 }, Relays, new HashSet<int> { 2, 9 }, out _, out var removed);
            CollectionAssert.AreEqual(new[] { 1, 3 }, r);
            Assert.AreEqual(2, removed);
        }

        [Test]
        public void Expander_AllBlocked_ReturnsEmpty() =>
            Assert.IsEmpty(WireTargetExpander.Expand(new[] { 5 }, null, new HashSet<int> { 5 }, out _, out _));

        [Test]
        public void Expander_NoRelays_KeepsOrderAndDropsDuplicates() =>
            CollectionAssert.AreEqual(new[] { 7, 5 }, WireTargetExpander.Expand(new[] { 7, 5, 7 }, null, null, out _, out _));
    }
}

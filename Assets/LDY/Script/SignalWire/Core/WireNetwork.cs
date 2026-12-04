using System;
using System.Collections.Generic;

namespace LDY.SignalWire.Core {
    // 경로 하나(연결 하나). SourceKey·TargetKeys는 같은 소스·같은 대상을 알아보는 정수 id다.
    public sealed class NetLinkInput {
        public int Id;
        public int SourceKey;
        public IReadOnlyList<int> TargetKeys = new int[0];
        public IReadOnlyList<WireCell> Cells = new WireCell[0];
    }

    // 합쳐진 선 한 구간의 소유 연결 하나. StartIndex는 그 연결 경로에서 이 구간을 처음 밟는 칸의 번호.
    public sealed class NetOwner {
        public int LinkId;
        public int StartIndex;
        public bool Forward;
    }

    // 꺾임·갈라짐·끝점·공중/지형 경계 사이의 직선 구간. 칸 사이 한 걸음이 40픽셀이다.
    public sealed class NetRun {
        public List<WireCell> Cells = new List<WireCell>();
        public bool Air;
        public List<NetOwner> Owners = new List<NetOwner>();
        public int Steps => Cells.Count - 1;
        public bool Horizontal => Cells.Count > 1 && Cells[0].Y == Cells[1].Y;
    }

    // 그려질 노드(꺾이는 곳, 갈라지는 곳). Owners는 (연결 id, 그 연결 경로에서의 칸 번호).
    public sealed class NetNode {
        public WireCell Cell;
        public bool Branch;
        public List<(int linkId, int index)> Owners = new List<(int, int)>();
    }

    // 여러 경로를 한 선 그물로 합친다. 같은 소스나 같은 대상을 공유하는 연결끼리만 합치고(겹쳐도 남남이면 따로 둔다),
    // 겹치는 칸 사이 걸음은 한 번만 남긴다. 갈라지는 곳과 꺾이는 곳에 노드를 둔다.
    public sealed class WireNetwork {
        public readonly List<NetRun> Runs = new List<NetRun>();
        public readonly List<NetNode> Nodes = new List<NetNode>();

        public static WireNetwork Build(IReadOnlyList<NetLinkInput> links, IWireGrid grid) {
            var net = new WireNetwork();
            foreach (var group in Groups(links)) net.BuildGroup(group, grid);
            return net;
        }

        private static List<List<NetLinkInput>> Groups(IReadOnlyList<NetLinkInput> links) {
            var parent = new int[links.Count];
            for (var i = 0; i < parent.Length; i++) parent[i] = i;
            int Find(int i) {
                while (parent[i] != i) i = parent[i] = parent[parent[i]];
                return i;
            }

            var bySource = new Dictionary<int, int>();
            var byTarget = new Dictionary<int, int>();
            for (var i = 0; i < links.Count; i++) {
                if (bySource.TryGetValue(links[i].SourceKey, out var s)) parent[Find(i)] = Find(s);
                else bySource[links[i].SourceKey] = i;
                foreach (var t in links[i].TargetKeys) {
                    if (byTarget.TryGetValue(t, out var o)) parent[Find(i)] = Find(o);
                    else byTarget[t] = i;
                }
            }

            var groups = new Dictionary<int, List<NetLinkInput>>();
            var order = new List<int>();
            for (var i = 0; i < links.Count; i++) {
                var root = Find(i);
                if (!groups.TryGetValue(root, out var list)) {
                    groups[root] = list = new List<NetLinkInput>();
                    order.Add(root);
                }

                list.Add(links[i]);
            }

            return order.ConvertAll(r => groups[r]);
        }

        private static (WireCell, WireCell) EdgeKey(WireCell a, WireCell b) =>
            a.X < b.X || (a.X == b.X && a.Y < b.Y) ? (a, b) : (b, a);

        private void BuildGroup(List<NetLinkInput> group, IWireGrid grid) {
            var adjacency = new Dictionary<WireCell, List<WireCell>>();
            var endpoints = new HashSet<WireCell>();
            var edges = new HashSet<(WireCell, WireCell)>();

            void Connect(WireCell a, WireCell b) {
                if (!edges.Add(EdgeKey(a, b))) return;
                if (!adjacency.TryGetValue(a, out var la)) adjacency[a] = la = new List<WireCell>();
                if (!adjacency.TryGetValue(b, out var lb)) adjacency[b] = lb = new List<WireCell>();
                la.Add(b);
                lb.Add(a);
            }

            foreach (var link in group) {
                if (link.Cells.Count == 0) continue;
                endpoints.Add(link.Cells[0]);
                endpoints.Add(link.Cells[link.Cells.Count - 1]);
                for (var i = 1; i < link.Cells.Count; i++) Connect(link.Cells[i - 1], link.Cells[i]);
                if (link.Cells.Count == 1 && !adjacency.ContainsKey(link.Cells[0])) adjacency[link.Cells[0]] = new List<WireCell>();
            }

            bool StepAir(WireCell a, WireCell b) => !(grid.IsGround(a.X, a.Y) && grid.IsGround(b.X, b.Y));

            bool IsTurn(WireCell c) {
                var n = adjacency[c];
                return n.Count == 2 && n[0].X != n[1].X && n[0].Y != n[1].Y;
            }

            bool IsBreak(WireCell c) {
                var n = adjacency[c];
                if (n.Count != 2) return true;
                if (endpoints.Contains(c) || IsTurn(c)) return true;
                return StepAir(c, n[0]) != StepAir(c, n[1]);
            }

            var visited = new HashSet<(WireCell, WireCell)>();
            var firstRun = Runs.Count;
            foreach (var kv in adjacency) {
                var start = kv.Key;
                if (!IsBreak(start)) continue;
                foreach (var first in kv.Value) {
                    if (visited.Contains(EdgeKey(start, first))) continue;
                    var run = new NetRun { Air = StepAir(start, first) };
                    run.Cells.Add(start);
                    var prev = start;
                    var cur = first;
                    visited.Add(EdgeKey(prev, cur));
                    run.Cells.Add(cur);
                    while (!IsBreak(cur)) {
                        var n = adjacency[cur];
                        var next = n[0].Equals(prev) ? n[1] : n[0];
                        visited.Add(EdgeKey(cur, next));
                        run.Cells.Add(next);
                        prev = cur;
                        cur = next;
                    }

                    Runs.Add(run);
                }
            }

            // 소유 연결: 구간의 첫 걸음을 같은 방향 또는 반대 방향으로 밟는 연결.
            for (var r = firstRun; r < Runs.Count; r++) {
                var run = Runs[r];
                var last = run.Cells.Count - 1;
                foreach (var link in group) {
                    var idx = IndexOf(link.Cells, run.Cells[0]);
                    if (idx < 0) continue;
                    if (idx + 1 < link.Cells.Count && link.Cells[idx + 1].Equals(run.Cells[1]))
                        run.Owners.Add(new NetOwner { LinkId = link.Id, StartIndex = idx, Forward = true });
                    else if (idx - 1 >= 0 && link.Cells[idx - 1].Equals(run.Cells[1]))
                        run.Owners.Add(new NetOwner { LinkId = link.Id, StartIndex = idx - last, Forward = false });
                }
            }

            foreach (var kv in adjacency) {
                var c = kv.Key;
                var branch = kv.Value.Count >= 3;
                if (!branch && !IsTurn(c)) continue;
                var node = new NetNode { Cell = c, Branch = branch };
                foreach (var link in group) {
                    var idx = IndexOf(link.Cells, c);
                    if (idx >= 0) node.Owners.Add((link.Id, idx));
                }

                Nodes.Add(node);
            }
        }

        private static int IndexOf(IReadOnlyList<WireCell> cells, WireCell c) {
            for (var i = 0; i < cells.Count; i++)
                if (cells[i].Equals(c))
                    return i;
            return -1;
        }

        // 연결이 fillSteps걸음만큼 차올랐을 때 이 구간이 찬 비율(0..1)과, 시작 쪽(Cells[0])에서부터 차는지.
        public static float RunFraction(NetRun run, NetOwner owner, float fillSteps, out bool fromFirstCell) {
            fromFirstCell = owner.Forward;
            var k = Math.Max(1, run.Steps);
            var done = Math.Min(k, Math.Max(0f, fillSteps - owner.StartIndex));
            return done / k;
        }

        public static bool NodeReached(NetNode node, int linkId, float fillSteps) {
            foreach (var (id, index) in node.Owners)
                if (id == linkId && fillSteps > 0f && fillSteps >= index)
                    return true;
            return false;
        }
    }
}

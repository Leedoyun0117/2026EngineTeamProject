using System;
using System.Collections.Generic;

namespace LDY.SignalWire.Core {
    // 타일 격자 위 4방향 A*. 칸 비용(지형 우선)과 꺾임 벌점으로 "가능하면 지형 속의 긴 직선"을 만든다.
    // 목표는 대상 칸 사각형 바깥에서 그 사각형에 맞닿은 칸이다(사각형 안은 지나가지 못한다).
    public static class GridRouter {
        private static readonly int[] Dx = { 1, -1, 0, 0 };
        private static readonly int[] Dy = { 0, 0, 1, -1 };
        private const int NoDir = 4;

        public static float CellCost(IWireGrid grid, int x, int y, WireRouteCosts c) {
            if (grid.IsGround(x, y)) return c.Ground;
            return c.Air + (grid.IsGround(x, y - 1) ? c.SurfaceExtra : 0f);
        }

        // goal*은 대상이 덮는 칸의 닫힌 범위. 경로가 없으면 null.
        public static List<WireCell> Find(IWireGrid grid, WireCell start, int goalMinX, int goalMinY, int goalMaxX, int goalMaxY,
            WireRouteCosts c, ISet<WireCell> reuse = null) {
            if (InRect(start.X, start.Y, goalMinX, goalMinY, goalMaxX, goalMaxY))
                return new List<WireCell> { start };
            if (IsGoal(start.X, start.Y, goalMinX, goalMinY, goalMaxX, goalMaxY))
                return new List<WireCell> { start };

            var minX = Math.Min(start.X, goalMinX) - c.Margin;
            var maxX = Math.Max(start.X, goalMaxX) + c.Margin;
            var minY = Math.Min(start.Y, goalMinY) - c.Margin;
            var maxY = Math.Max(start.Y, goalMaxY) + c.Margin;
            var w = maxX - minX + 1;
            var h = maxY - minY + 1;
            var size = w * h * 5;
            var g = new float[size];
            var parent = new int[size];
            var closed = new bool[size];
            for (var i = 0; i < size; i++) {
                g[i] = float.MaxValue;
                parent[i] = -1;
            }

            int Index(int x, int y, int d) => (((x - minX) * h) + (y - minY)) * 5 + d;
            var minStep = Math.Min(c.Ground, c.Air) * c.ReuseFactor;

            float Heuristic(int x, int y) {
                var dx = Math.Max(Math.Max(goalMinX - x, 0), x - goalMaxX);
                var dy = Math.Max(Math.Max(goalMinY - y, 0), y - goalMaxY);
                return Math.Max(0, dx + dy - 1) * minStep;
            }

            var heap = new Heap();
            var s0 = Index(start.X, start.Y, NoDir);
            g[s0] = 0f;
            heap.Push(Heuristic(start.X, start.Y), s0);
            var expansions = 0;

            while (heap.Count > 0) {
                var state = heap.Pop();
                if (closed[state]) continue;
                closed[state] = true;
                if (++expansions > c.MaxExpansions) return null;

                var d = state % 5;
                var cellIndex = state / 5;
                var x = cellIndex / h + minX;
                var y = cellIndex % h + minY;
                if (state != s0 && IsGoal(x, y, goalMinX, goalMinY, goalMaxX, goalMaxY))
                    return Rebuild(parent, state, h, minX, minY);

                for (var nd = 0; nd < 4; nd++) {
                    var nx = x + Dx[nd];
                    var ny = y + Dy[nd];
                    if (nx < minX || nx > maxX || ny < minY || ny > maxY) continue;
                    if (InRect(nx, ny, goalMinX, goalMinY, goalMaxX, goalMaxY)) continue;
                    var cost = CellCost(grid, nx, ny, c);
                    if (reuse != null && reuse.Contains(new WireCell(nx, ny))) cost *= c.ReuseFactor;
                    if (d != NoDir && d != nd) cost += c.Turn;
                    var next = Index(nx, ny, nd);
                    var ng = g[state] + cost;
                    if (ng >= g[next]) continue;
                    g[next] = ng;
                    parent[next] = state;
                    heap.Push(ng + Heuristic(nx, ny), next);
                }
            }

            return null;
        }

        private static bool InRect(int x, int y, int x0, int y0, int x1, int y1) => x >= x0 && x <= x1 && y >= y0 && y <= y1;

        private static bool IsGoal(int x, int y, int x0, int y0, int x1, int y1) {
            if (InRect(x, y, x0, y0, x1, y1)) return false;
            for (var d = 0; d < 4; d++)
                if (InRect(x + Dx[d], y + Dy[d], x0, y0, x1, y1))
                    return true;
            return false;
        }

        private static List<WireCell> Rebuild(int[] parent, int state, int h, int minX, int minY) {
            var cells = new List<WireCell>();
            for (var s = state; s >= 0; s = parent[s]) {
                var ci = s / 5;
                cells.Add(new WireCell(ci / h + minX, ci % h + minY));
            }

            cells.Reverse();
            return cells;
        }

        private sealed class Heap {
            private readonly List<(float f, int state)> _items = new List<(float, int)>();
            public int Count => _items.Count;

            public void Push(float f, int state) {
                _items.Add((f, state));
                var i = _items.Count - 1;
                while (i > 0) {
                    var p = (i - 1) / 2;
                    if (_items[p].f <= _items[i].f) break;
                    (_items[p], _items[i]) = (_items[i], _items[p]);
                    i = p;
                }
            }

            public int Pop() {
                var top = _items[0].state;
                var last = _items[_items.Count - 1];
                _items.RemoveAt(_items.Count - 1);
                if (_items.Count == 0) return top;
                _items[0] = last;
                var i = 0;
                while (true) {
                    var l = i * 2 + 1;
                    var r = l + 1;
                    var m = i;
                    if (l < _items.Count && _items[l].f < _items[m].f) m = l;
                    if (r < _items.Count && _items[r].f < _items[m].f) m = r;
                    if (m == i) break;
                    (_items[m], _items[i]) = (_items[i], _items[m]);
                    i = m;
                }

                return top;
            }
        }
    }
}

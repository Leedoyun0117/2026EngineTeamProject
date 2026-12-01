using System;
using System.Collections.Generic;

namespace LDY.StageImport.Core {
    // 붙어 있는 piston 칸 덩어리 하나 → 피스톤 하나. 덩어리를 덮는 사각형이 머리.
    // 천장 고정(Down, 기본): 머리 윗변 가운데 위로 처음 만나는 단단한 칸 아랫변이 고정점.
    // 바닥 고정(Up): 머리 아랫변 가운데 아래로 처음 만나는 단단한 칸 윗변이 고정점.
    public readonly struct PistonLayout {
        public PistonLayout(GridRect head, float anchorX, float anchorY, bool isRectangle)
            : this(head, anchorX, anchorY, isRectangle, new[] { anchorX }) {
        }

        public PistonLayout(GridRect head, float anchorX, float anchorY, bool isRectangle, IReadOnlyList<float> rodXs)
            : this(head, anchorX, anchorY, isRectangle, rodXs, false) {
        }

        public PistonLayout(GridRect head, float anchorX, float anchorY, bool isRectangle, IReadOnlyList<float> rodXs, bool fromFloor) {
            Head = head;
            AnchorX = anchorX;
            AnchorY = anchorY;
            IsRectangle = isRectangle;
            RodXs = rodXs;
            FromFloor = fromFloor;
        }

        public GridRect Head { get; }
        public float AnchorX { get; }
        public float AnchorY { get; }
        public bool FromFloor { get; }
        public float RodLength => FromFloor ? Head.Y - AnchorY : AnchorY - (Head.Y + Head.Height);
        public bool IsRectangle { get; }

        // 기둥 중심 x(월드 좌표). 맵에 기둥 칸이 있으면 그 열마다, 없으면 머리 가운데 하나.
        public IReadOnlyList<float> RodXs { get; }
    }

    // 방향 자동 판단 결과. FromFloor = Up.
    public readonly struct PistonMountGuess {
        public PistonMountGuess(bool fromFloor, string reason) {
            FromFloor = fromFloor;
            Reason = reason;
        }

        public bool FromFloor { get; }
        public string Reason { get; }
    }

    public static class PistonClusterLayout {
        public static PistonLayout From(IReadOnlyList<GridPoint> cells, Func<int, int, bool> isSolid, int mapHeight) =>
            From(cells, isSolid, mapHeight, null);

        // isPillar: 기둥 칸. 머리와 고정면 사이에 있는 기둥 칸의 열마다 기둥을 세우고, 고정점은 그 열들 중 머리에 가장 가까운 면.
        public static PistonLayout From(IReadOnlyList<GridPoint> cells, Func<int, int, bool> isSolid, int mapHeight,
            Func<int, int, bool> isPillar) => From(cells, isSolid, mapHeight, isPillar, false);

        public static PistonLayout From(IReadOnlyList<GridPoint> cells, Func<int, int, bool> isSolid, int mapHeight,
            Func<int, int, bool> isPillar, bool fromFloor) {
            var head = Bounds(cells);
            var pillars = PillarColumns(head, isSolid, isPillar, mapHeight, fromFloor);
            var columns = pillars.Count > 0 ? pillars : new List<int>(MiddleColumns(head));

            float anchorY;
            if (fromFloor) {
                var floor = 0;
                foreach (var x in columns) floor = Math.Max(floor, FloorBelow(x, head.Y, isSolid));
                anchorY = floor;
            }
            else {
                var ceiling = mapHeight;
                foreach (var x in columns) ceiling = Math.Min(ceiling, CeilingAbove(x, head.Y + head.Height, isSolid, mapHeight));
                anchorY = ceiling;
            }

            var rods = new List<float>();
            if (pillars.Count == 0) rods.Add(head.CenterX);
            else foreach (var x in pillars) rods.Add(x + 0.5f);
            return new PistonLayout(head, head.CenterX, anchorY, cells.Count == head.Width * head.Height, rods, fromFloor);
        }

        // 머리 위가 천장이면 Down, 머리 아래가 바닥이고 위가 비어 있으면 Up, 둘 다 없으면 Down(기본).
        // 위아래를 보는 열은 기둥을 세울 열과 같다(기둥 칸 열, 없으면 가운데).
        public static PistonMountGuess Guess(IReadOnlyList<GridPoint> cells, Func<int, int, bool> isSolid, int mapHeight,
            Func<int, int, bool> isPillar) {
            var head = Bounds(cells);
            var above = PillarColumns(head, isSolid, isPillar, mapHeight, false);
            var below = PillarColumns(head, isSolid, isPillar, mapHeight, true);
            if (above.Count > 0 && below.Count == 0) return new PistonMountGuess(false, "머리 위에 기둥 칸");
            if (below.Count > 0 && above.Count == 0) return new PistonMountGuess(true, "머리 아래에 기둥 칸");

            var columns = new List<int>(MiddleColumns(head));
            int top = head.Y + head.Height, ceiling = mapHeight, floor = -1;
            foreach (var x in columns) {
                ceiling = Math.Min(ceiling, CeilingAbove(x, top, isSolid, mapHeight));
                floor = Math.Max(floor, FloorBelow(x, head.Y, isSolid) - 1);
            }

            if (ceiling < mapHeight) return new PistonMountGuess(false, $"머리 위 천장 y {ceiling}" + (ceiling == top ? "(맞닿음)" : $"(틈 {ceiling - top})"));
            if (floor >= 0) return new PistonMountGuess(true, $"머리 위가 비어 있고 아래 바닥 윗면 y {floor + 1}" + (floor + 1 == head.Y ? "(맞닿음)" : $"(틈 {head.Y - floor - 1})"));
            return new PistonMountGuess(false, "위아래 모두 비어 있음 → 기본값 Down");
        }

        private static GridRect Bounds(IReadOnlyList<GridPoint> cells) {
            if (cells == null || cells.Count == 0) throw new ArgumentException("빈 덩어리", nameof(cells));
            int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
            foreach (var c in cells) {
                minX = Math.Min(minX, c.X);
                minY = Math.Min(minY, c.Y);
                maxX = Math.Max(maxX, c.X);
                maxY = Math.Max(maxY, c.Y);
            }

            return new GridRect(minX, minY, maxX - minX + 1, maxY - minY + 1);
        }

        // 머리와 고정면 사이(위: 머리 윗변~천장, 아래: 바닥~머리 아랫변)에 기둥 칸이 있는 열.
        private static List<int> PillarColumns(GridRect head, Func<int, int, bool> isSolid, Func<int, int, bool> isPillar,
            int mapHeight, bool below) {
            var list = new List<int>();
            if (isPillar == null) return list;
            var top = head.Y + head.Height;
            for (var x = head.X; x < head.X + head.Width; x++) {
                if (below) {
                    var floor = FloorBelow(x, head.Y, isSolid);
                    for (var y = head.Y - 1; y >= floor; y--) {
                        if (!isPillar(x, y)) continue;
                        list.Add(x);
                        break;
                    }
                }
                else {
                    var ceiling = CeilingAbove(x, top, isSolid, mapHeight);
                    for (var y = top; y < ceiling; y++) {
                        if (!isPillar(x, y)) continue;
                        list.Add(x);
                        break;
                    }
                }
            }

            return list;
        }

        private static IEnumerable<int> MiddleColumns(GridRect head) {
            var left = head.X + (head.Width - 1) / 2;
            yield return left;
            if (head.Width % 2 == 0) yield return left + 1;
        }

        private static int CeilingAbove(int x, int fromY, Func<int, int, bool> isSolid, int mapHeight) {
            for (var y = fromY; y < mapHeight; y++)
                if (isSolid(x, y))
                    return y;
            return mapHeight;
        }

        // 머리 아랫변(headBottom) 아래로 처음 만나는 단단한 칸의 윗변 y. 없으면 0(맵 바닥).
        private static int FloorBelow(int x, int headBottom, Func<int, int, bool> isSolid) {
            for (var y = headBottom - 1; y >= 0; y--)
                if (isSolid(x, y))
                    return y + 1;
            return 0;
        }
    }
}

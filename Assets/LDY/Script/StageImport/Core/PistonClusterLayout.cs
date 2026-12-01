using System;
using System.Collections.Generic;

namespace LDY.StageImport.Core {
    // 붙어 있는 piston 칸 덩어리 하나 → 피스톤 하나. 덩어리를 덮는 사각형이 머리, 머리 윗변 가운데 위로 처음 만나는 단단한 칸 아랫변이 천장 고정점.
    public readonly struct PistonLayout {
        public PistonLayout(GridRect head, float anchorX, float anchorY, bool isRectangle)
            : this(head, anchorX, anchorY, isRectangle, new[] { anchorX }) {
        }

        public PistonLayout(GridRect head, float anchorX, float anchorY, bool isRectangle, IReadOnlyList<float> rodXs) {
            Head = head;
            AnchorX = anchorX;
            AnchorY = anchorY;
            IsRectangle = isRectangle;
            RodXs = rodXs;
        }

        public GridRect Head { get; }
        public float AnchorX { get; }
        public float AnchorY { get; }
        public float RodLength => AnchorY - (Head.Y + Head.Height);
        public bool IsRectangle { get; }

        // 기둥 중심 x(월드 좌표). 맵에 기둥 칸이 있으면 그 열마다, 없으면 머리 가운데 하나.
        public IReadOnlyList<float> RodXs { get; }
    }

    public static class PistonClusterLayout {
        public static PistonLayout From(IReadOnlyList<GridPoint> cells, Func<int, int, bool> isSolid, int mapHeight) =>
            From(cells, isSolid, mapHeight, null);

        // isPillar: 기둥 칸. 머리 위(머리 윗변 ~ 그 열의 천장 사이)에 있는 기둥 칸의 열마다 기둥을 세우고, 천장은 그 열들 중 가장 낮은 것.
        public static PistonLayout From(IReadOnlyList<GridPoint> cells, Func<int, int, bool> isSolid, int mapHeight,
            Func<int, int, bool> isPillar) {
            if (cells == null || cells.Count == 0) throw new ArgumentException("빈 덩어리", nameof(cells));

            int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
            foreach (var c in cells) {
                minX = Math.Min(minX, c.X);
                minY = Math.Min(minY, c.Y);
                maxX = Math.Max(maxX, c.X);
                maxY = Math.Max(maxY, c.Y);
            }

            var head = new GridRect(minX, minY, maxX - minX + 1, maxY - minY + 1);
            var top = head.Y + head.Height;
            var pillars = PillarColumns(head, isSolid, isPillar, mapHeight);
            var columns = pillars.Count > 0 ? pillars : new List<int>(MiddleColumns(head));
            var ceiling = mapHeight;
            foreach (var x in columns)
                ceiling = Math.Min(ceiling, CeilingAbove(x, top, isSolid, mapHeight));

            var rods = new List<float>();
            if (pillars.Count == 0) rods.Add(head.CenterX);
            else foreach (var x in pillars) rods.Add(x + 0.5f);
            return new PistonLayout(head, head.CenterX, ceiling, cells.Count == head.Width * head.Height, rods);
        }

        private static List<int> PillarColumns(GridRect head, Func<int, int, bool> isSolid, Func<int, int, bool> isPillar, int mapHeight) {
            var list = new List<int>();
            if (isPillar == null) return list;
            var top = head.Y + head.Height;
            for (var x = head.X; x < head.X + head.Width; x++) {
                var ceiling = CeilingAbove(x, top, isSolid, mapHeight);
                for (var y = top; y < ceiling; y++) {
                    if (!isPillar(x, y)) continue;
                    list.Add(x);
                    break;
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
    }
}

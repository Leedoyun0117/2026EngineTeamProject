using System;
using System.Collections.Generic;

namespace LDY.StageImport.Core {
    // 붙어 있는 piston 칸 덩어리 하나 → 피스톤 하나. 덩어리를 덮는 사각형이 머리, 머리 윗변 가운데 위로 처음 만나는 단단한 칸 아랫변이 천장 고정점.
    public readonly struct PistonLayout {
        public PistonLayout(GridRect head, float anchorX, float anchorY, bool isRectangle) {
            Head = head;
            AnchorX = anchorX;
            AnchorY = anchorY;
            IsRectangle = isRectangle;
        }

        public GridRect Head { get; }
        public float AnchorX { get; }
        public float AnchorY { get; }
        public float RodLength => AnchorY - (Head.Y + Head.Height);
        public bool IsRectangle { get; }
    }

    public static class PistonClusterLayout {
        public static PistonLayout From(IReadOnlyList<GridPoint> cells, Func<int, int, bool> isSolid, int mapHeight) {
            if (cells == null || cells.Count == 0) throw new ArgumentException("빈 덩어리", nameof(cells));

            int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
            foreach (var c in cells) {
                minX = Math.Min(minX, c.X);
                minY = Math.Min(minY, c.Y);
                maxX = Math.Max(maxX, c.X);
                maxY = Math.Max(maxY, c.Y);
            }

            var head = new GridRect(minX, minY, maxX - minX + 1, maxY - minY + 1);
            var ceiling = mapHeight;
            foreach (var x in MiddleColumns(head))
                ceiling = Math.Min(ceiling, CeilingAbove(x, head.Y + head.Height, isSolid, mapHeight));

            return new PistonLayout(head, head.CenterX, ceiling, cells.Count == head.Width * head.Height);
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

using System;

namespace LDY.SignalWire.Core {
    // 칸 → 픽셀 좌표 규칙. 선은 칸의 가로 중심을 지나고, 세로로는 칸 윗면에서 depth 아래를 지난다.
    // 가로선의 높이는 칸 행마다 하나로 고정해서(지형·공중 모두) 지형과 공중이 이어져도 어긋나지 않는다.
    public readonly struct WireLattice {
        public readonly int Ppu;
        public readonly int LineOffsetY;   // 칸 아래 모서리에서 선 중심까지(픽셀)

        public WireLattice(int ppu, float depthCells) {
            Ppu = ppu < 1 ? PixelGrid.DefaultPixelsPerUnit : ppu;
            var depthPx = (int)Math.Round(Math.Min(0.95f, Math.Max(0.05f, depthCells)) * Ppu);
            LineOffsetY = Ppu - depthPx;
        }

        public int CenterX(WireCell c) => c.X * Ppu + Ppu / 2;
        public int CenterY(WireCell c) => c.Y * Ppu + LineOffsetY;
        public int TopY(WireCell c) => (c.Y + 1) * Ppu;
        public int LeftX(WireCell c) => c.X * Ppu;
        public int RightX(WireCell c) => (c.X + 1) * Ppu;

        public static WireCell CellOf(float worldX, float worldY) => new WireCell((int)Math.Floor(worldX), (int)Math.Floor(worldY));
    }
}

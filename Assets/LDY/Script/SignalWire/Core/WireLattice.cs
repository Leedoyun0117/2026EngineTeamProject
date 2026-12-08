using System;

namespace LDY.SignalWire.Core {
    // 선은 칸 가로 중심, 세로로는 칸 윗면에서 depth 아래를 지남
    // 가로선 높이를 칸 행마다 하나로 고정(지형·공중 공통) → 지형과 공중이 이어져도 안 어긋남
    public readonly struct WireLattice {
        public readonly int Ppu;
        public readonly int LineOffsetY; // 칸 아래 모서리 → 선 중심(픽셀)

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

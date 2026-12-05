using System;

namespace LDY.SignalWire.Core {
    // 픽셀 격자 스냅. 1칸 = pixelsPerUnit 픽셀(이 프로젝트 그림은 40).
    public static class PixelGrid {
        public const int DefaultPixelsPerUnit = 40;

        public static float Snap(float value, int pixelsPerUnit) {
            if (pixelsPerUnit <= 0) return value;
            return (float)Math.Round(value * pixelsPerUnit) / pixelsPerUnit;
        }

        public static WirePoint Snap(WirePoint p, int pixelsPerUnit) =>
            new WirePoint(Snap(p.X, pixelsPerUnit), Snap(p.Y, pixelsPerUnit));
    }
}

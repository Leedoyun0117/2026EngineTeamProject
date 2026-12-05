using System;

namespace LDY.SignalWire.Core {
    // 대상(문, 묶음)의 월드 경계 상자. 묶음이면 안의 모든 조각을 감싼 상자다.
    public readonly struct WireBox {
        public readonly float MinX;
        public readonly float MinY;
        public readonly float MaxX;
        public readonly float MaxY;

        public WireBox(float minX, float minY, float maxX, float maxY) {
            MinX = Math.Min(minX, maxX);
            MaxX = Math.Max(minX, maxX);
            MinY = Math.Min(minY, maxY);
            MaxY = Math.Max(minY, maxY);
        }

        public static WireBox AroundPoint(float x, float y, float halfSize) =>
            new WireBox(x - halfSize, y - halfSize, x + halfSize, y + halfSize);

        public float CenterX => (MinX + MaxX) * 0.5f;
        public float CenterY => (MinY + MaxY) * 0.5f;

        public bool Contains(WirePoint p) => p.X >= MinX && p.X <= MaxX && p.Y >= MinY && p.Y <= MaxY;

        public WireBox Union(WireBox other) =>
            new WireBox(Math.Min(MinX, other.MinX), Math.Min(MinY, other.MinY), Math.Max(MaxX, other.MaxX), Math.Max(MaxY, other.MaxY));

        // 두 상자 사이의 빈 간격(겹치면 0). x·y 중 큰 쪽이 아니라 실제 유클리드 간격.
        public float GapTo(WireBox other) {
            var dx = Math.Max(0f, Math.Max(other.MinX - MaxX, MinX - other.MaxX));
            var dy = Math.Max(0f, Math.Max(other.MinY - MaxY, MinY - other.MaxY));
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        // 상자 경계 위에서 from에 가장 가까운 점. from이 밖이면 상자에 붙인(clamp) 점이고,
        // 안이면 가장 가까운 변으로 밀어낸 점이다.
        public WirePoint ClosestBoundaryPoint(WirePoint from) {
            if (!Contains(from))
                return new WirePoint(Clamp(from.X, MinX, MaxX), Clamp(from.Y, MinY, MaxY));

            var left = from.X - MinX;
            var right = MaxX - from.X;
            var bottom = from.Y - MinY;
            var top = MaxY - from.Y;
            var best = Math.Min(Math.Min(left, right), Math.Min(bottom, top));
            if (best == left) return new WirePoint(MinX, from.Y);
            if (best == right) return new WirePoint(MaxX, from.Y);
            if (best == bottom) return new WirePoint(from.X, MinY);
            return new WirePoint(from.X, MaxY);
        }

        private static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;
    }
}

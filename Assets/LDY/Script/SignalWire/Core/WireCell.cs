using System;

namespace LDY.SignalWire.Core {
    // 타일 격자 칸 하나(정수 칸 좌표, 칸 (x, y)는 월드 [x, x+1) × [y, y+1)).
    public readonly struct WireCell : IEquatable<WireCell> {
        public readonly int X;
        public readonly int Y;

        public WireCell(int x, int y) {
            X = x;
            Y = y;
        }

        public bool Equals(WireCell other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is WireCell other && Equals(other);
        public override int GetHashCode() => unchecked((X * 397) ^ Y);
        public override string ToString() => X + "," + Y;
    }

    // 경로 계산이 지형을 묻는 창구. 실제 구현은 타일맵을 읽는다.
    public interface IWireGrid {
        bool IsGround(int x, int y);
    }

    public enum WirePhase {
        Dim,
        Travel,
        Lit
    }
}

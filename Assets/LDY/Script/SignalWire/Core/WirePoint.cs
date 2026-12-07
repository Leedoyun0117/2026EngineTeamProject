using System;

namespace LDY.SignalWire.Core {
    // 월드 좌표, 칸 단위. UnityEngine 벡터 타입과 이름 충돌 방지용 별도 타입
    public readonly struct WirePoint : IEquatable<WirePoint> {
        public readonly float X;
        public readonly float Y;

        public WirePoint(float x, float y) {
            X = x;
            Y = y;
        }

        public bool Equals(WirePoint other) => X.Equals(other.X) && Y.Equals(other.Y);
        public override bool Equals(object obj) => obj is WirePoint other && Equals(other);
        public override int GetHashCode() => unchecked((X.GetHashCode() * 397) ^ Y.GetHashCode());
        public override string ToString() => "(" + X + ", " + Y + ")";
    }
}

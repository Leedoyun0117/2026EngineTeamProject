using System;

namespace LDY.SignalWire.Core {
    // 지형 칸 싸게, 빈 공간 비싸게, 바닥 바로 위 빈 칸(플레이어·오브젝트가 서는 칸)은 추가 비용
    public readonly struct WireRouteCosts {
        public readonly float Ground;
        public readonly float Air;
        public readonly float SurfaceExtra;
        public readonly float Turn;
        public readonly float ReuseFactor;
        public readonly int Margin;
        public readonly int MaxExpansions;

        public WireRouteCosts(float ground, float air, float surfaceExtra, float turn, float reuseFactor = 0.4f, int margin = 10, int maxExpansions = 60000) {
            Ground = Math.Max(0.1f, ground);
            Air = Math.Max(0.1f, air);
            SurfaceExtra = Math.Max(0f, surfaceExtra);
            Turn = Math.Max(0f, turn);
            ReuseFactor = Math.Min(1f, Math.Max(0.05f, reuseFactor));
            Margin = Math.Max(1, margin);
            MaxExpansions = Math.Max(100, maxExpansions);
        }

        public static WireRouteCosts Default => new WireRouteCosts(1f, 8f, 40f, 3f);
    }
}

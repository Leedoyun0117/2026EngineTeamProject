using System;

namespace LDY.Hud.Core {
    // 멈춤/풀림 연출의 시간 곡선. 위치·크기는 전부 정수 칸이라 픽셀 격자를 벗어나지 않는다.
    public static class StopCueMotion {
        public const float MaxFlashSeconds = 0.06f;
        public const float MaxHitStopSeconds = 0.04f;

        public static float FlashSeconds(float requested) => Math.Max(0f, Math.Min(requested, MaxFlashSeconds));

        public static float HitStopSeconds(float requested) => Math.Max(0f, Math.Min(requested, MaxHitStopSeconds));

        // 번쩍임: 켜져 있는 동안 1, 끝나면 0(중간 값 없음).
        public static float Flash(float elapsed, float seconds) =>
            seconds > 0f && elapsed >= 0f && elapsed < seconds ? 1f : 0f;

        // 퍼지는 링: 칸 단위 반지름. 1칸에서 시작해 maxRadius칸까지.
        public static int RingRadius(float elapsed, float seconds, int maxRadius) {
            if (maxRadius <= 0 || seconds <= 0f)
                return 0;
            if (elapsed >= seconds)
                return maxRadius;

            var step = (int)Math.Floor(Math.Max(0f, elapsed) / seconds * maxRadius);
            return Math.Max(1, Math.Min(maxRadius, step + 1));
        }

        // 사라지는 정도 4단계(1, 0.75, 0.5, 0.25, 끝 0). 부드럽게 변하지 않는다.
        public static float Fade(float elapsed, float seconds) {
            if (seconds <= 0f || elapsed >= seconds)
                return 0f;

            var stage = (int)Math.Floor(Math.Max(0f, elapsed) / seconds * 4f);
            return 1f - stage * 0.25f;
        }

        // 파편 i(0..count-1)의 elapsed 시점 위치(칸). 사방으로 고르게 퍼지고, 홀수 번째는 조금 덜 멀리 간다.
        public static PixelCell DebrisCell(int index, int count, float elapsed, float cellsPerSecond) {
            if (count <= 0)
                return default;

            var angle = 2.0 * Math.PI * index / count + Math.PI / count;
            var distance = Math.Max(0f, elapsed) * cellsPerSecond * (index % 2 == 0 ? 1f : 0.7f);
            return new PixelCell((int)Math.Round(Math.Cos(angle) * distance, MidpointRounding.AwayFromZero),
                (int)Math.Round(Math.Sin(angle) * distance, MidpointRounding.AwayFromZero));
        }

        // 효과 강도(0..1)에 따른 개수.
        public static int Scaled(int count, float intensity) =>
            Math.Max(0, (int)Math.Round(count * Math.Max(0f, Math.Min(1f, intensity)), MidpointRounding.AwayFromZero));
    }
}

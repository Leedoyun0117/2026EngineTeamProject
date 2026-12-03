using System;

namespace LDY.Flow.Core {
    // 화면 전체가 짧게 하얗게 번쩍이는 연출의 밝기 곡선. 엔진을 모른다.
    // 올라가는 구간(Rise, 짧게) → 가장 밝은 채 머무름(씬 활성화처럼 프레임이 멈추는 일은 여기서 한다) → 줄어드는 구간(Fall, 눈에 보이게 길게).
    // 머무름의 길이는 바깥(실제 작업 시간)이 정하므로 곡선은 두 구간만 안다. 줄어드는 구간은 새 장면이 실제로 그려진 뒤에 시작해야 한다.
    //
    // 길이 근거: 0.1초 안팎의 번쩍임은 한두 프레임짜리 깜빡임으로 읽혀서 "화면이 이상하다"로 보인다.
    // 총 0.35초면 60fps에서 올라감 약 4프레임, 줄어듦 약 17프레임이라 밝아졌다 사라지는 모양이 눈에 들어온다.
    public static class FlashCurve {
        public const float RiseFraction = 0.17f;

        public static float RiseSeconds(float totalSeconds) => Math.Max(0f, totalSeconds) * RiseFraction;

        public static float FallSeconds(float totalSeconds) => Math.Max(0f, totalSeconds) * (1f - RiseFraction);

        // 0 → 1(직선). 구간이 0이면 바로 1.
        public static float RiseAlpha(float elapsedSeconds, float riseSeconds) =>
            riseSeconds <= 0f ? 1f : Clamp01(elapsedSeconds / riseSeconds);

        // 1 → 0. 처음에 밝음이 조금 남았다가 뒤로 갈수록 빨리 빠지는 곡선((1-t)^2)이라 새 장면이 서서히 드러난다. 구간이 0이면 바로 0.
        public static float FallAlpha(float elapsedSeconds, float fallSeconds) {
            if (fallSeconds <= 0f) return 0f;
            var rest = 1f - Clamp01(elapsedSeconds / fallSeconds);
            return rest * rest;
        }

        public static bool IsDone(float elapsedSeconds, float durationSeconds) =>
            durationSeconds <= 0f || elapsedSeconds >= durationSeconds;

        private static float Clamp01(float value) => Math.Max(0f, Math.Min(1f, value));
    }
}

using System;

namespace LDY.Flow.Core {
    // 화면 전체 흰색 번쩍임 밝기 곡선. 엔진 의존 없음
    // Rise(짧게) → 최대 밝기 유지(씬 활성화처럼 프레임 멈추는 작업은 여기서) → Fall(눈에 보이게 길게)
    // 유지 길이는 외부(실제 작업 시간)가 정해서 곡선은 두 구간만 앎. Fall은 새 장면이 실제로 그려진 뒤 시작해야 함
    //
    // 길이 근거: 0.1초 안팎은 한두 프레임 깜빡임으로 읽혀서 "화면 버그"처럼 보임
    // 총 0.35초면 60fps 기준 상승 약 4프레임, 하강 약 17프레임이라 밝아졌다 사라지는 모양이 인지됨
    public static class FlashCurve {
        public const float RiseFraction = 0.17f;

        public static float RiseSeconds(float totalSeconds) => Math.Max(0f, totalSeconds) * RiseFraction;

        public static float FallSeconds(float totalSeconds) => Math.Max(0f, totalSeconds) * (1f - RiseFraction);

        // 0 → 1 선형. 구간 0이면 즉시 1
        public static float RiseAlpha(float elapsedSeconds, float riseSeconds) =>
            riseSeconds <= 0f ? 1f : Clamp01(elapsedSeconds / riseSeconds);

        // 1 → 0, (1-t)^2라 초반엔 밝음이 남고 뒤로 갈수록 빨리 빠져서 새 장면이 서서히 드러남. 구간 0이면 즉시 0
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

using System;

namespace LDY.Flow.Core {
    // 위→아래 등장 모션 수학. 엔진 의존 없음
    // 캔버스 px(640x360 격자 한 칸) 단위, 항상 정수 반올림 - 도트 번짐 방지
    public static class UiSlideMath {
        public static float EaseOutCubic(float t) {
            var clamped = Math.Max(0f, Math.Min(1f, t));
            var rest = 1f - clamped;
            return 1f - rest * rest * rest;
        }

        public static bool IsDone(float elapsedSeconds, float durationSeconds) =>
            durationSeconds <= 0f || elapsedSeconds >= durationSeconds;

        // 최종 위치에서 위로 떠 있는 거리(+ = 위). 시작 travelPixels, 끝 0
        public static float Offset(float elapsedSeconds, float durationSeconds, float travelPixels) {
            if (IsDone(elapsedSeconds, durationSeconds) || travelPixels <= 0f) return 0f;
            var eased = EaseOutCubic(elapsedSeconds / durationSeconds);
            return (float)Math.Round((1f - eased) * travelPixels, MidpointRounding.AwayFromZero);
        }

        // 닫힐 때 위로 올라간 거리(+ = 위). 시작 0, 끝 travelPixels, EaseIn
        public static float ExitOffset(float elapsedSeconds, float durationSeconds, float travelPixels) {
            if (travelPixels <= 0f) return 0f;
            if (IsDone(elapsedSeconds, durationSeconds)) return travelPixels;
            var t = Math.Max(0f, elapsedSeconds / durationSeconds);
            return (float)Math.Round(t * t * t * travelPixels, MidpointRounding.AwayFromZero);
        }
    }
}

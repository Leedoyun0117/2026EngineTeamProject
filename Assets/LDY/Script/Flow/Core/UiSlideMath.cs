using System;

namespace LDY.Flow.Core {
    // UI가 위에서 아래로 내려오며 나타나는 움직임의 수학. 엔진을 모른다.
    // 거리는 캔버스 픽셀(= 640x360 기준 격자 한 칸) 단위이고 항상 정수로 반올림해서 픽셀 아트가 번지지 않는다.
    public static class UiSlideMath {
        public static float EaseOutCubic(float t) {
            var clamped = Math.Max(0f, Math.Min(1f, t));
            var rest = 1f - clamped;
            return 1f - rest * rest * rest;
        }

        public static bool IsDone(float elapsedSeconds, float durationSeconds) =>
            durationSeconds <= 0f || elapsedSeconds >= durationSeconds;

        // 최종 위치에서 위로 얼마나 떠 있는가(+가 위). 시작은 travelPixels, 끝은 0.
        public static float Offset(float elapsedSeconds, float durationSeconds, float travelPixels) {
            if (IsDone(elapsedSeconds, durationSeconds) || travelPixels <= 0f) return 0f;
            var eased = EaseOutCubic(elapsedSeconds / durationSeconds);
            return (float)Math.Round((1f - eased) * travelPixels, MidpointRounding.AwayFromZero);
        }

        // 닫힐 때 자리에서 위로 얼마나 올라갔는가(+가 위). 시작은 0, 끝은 travelPixels. 처음엔 느리고 뒤로 갈수록 빨라진다(EaseIn).
        public static float ExitOffset(float elapsedSeconds, float durationSeconds, float travelPixels) {
            if (travelPixels <= 0f) return 0f;
            if (IsDone(elapsedSeconds, durationSeconds)) return travelPixels;
            var t = Math.Max(0f, elapsedSeconds / durationSeconds);
            return (float)Math.Round(t * t * t * travelPixels, MidpointRounding.AwayFromZero);
        }
    }
}

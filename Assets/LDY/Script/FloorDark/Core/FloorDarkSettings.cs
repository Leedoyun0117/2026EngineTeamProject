using System;

namespace LDY.FloorDark {
    // 계산엔 Safe* 읽기 값만 사용
    [Serializable]
    public sealed class FloorDarkSettings {
        public const float DefaultDarkAlpha = 0.97f;
        public const float DefaultFadeSeconds = 0.3f;

        // 거의 검정 0.97(윤곽 힌트 없음)
        public float darkAlpha = DefaultDarkAlpha;

        public float litAlpha = 0f;

        // 완전 어둠 ↔ 완전 밝음 소요 시간(초, unscaled). 0 이하면 즉시
        public float fadeSeconds = DefaultFadeSeconds;

        public float SafeDarkAlpha => Clamp01(darkAlpha);
        public float SafeLitAlpha => Clamp01(litAlpha);
        public float SafeFadeSeconds => float.IsNaN(fadeSeconds) || fadeSeconds < 0f ? 0f : fadeSeconds;

        public float TargetAlpha(bool lit) => lit ? SafeLitAlpha : SafeDarkAlpha;

        private static float Clamp01(float value) => float.IsNaN(value) ? 0f : value < 0f ? 0f : value > 1f ? 1f : value;
    }
}

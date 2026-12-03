using System;

namespace LDY.FloorDark {
    // 층별 어둠의 조절 값. 인스펙터에서 고치고, 계산은 아래 읽기 값(Safe*)만 쓴다.
    [Serializable]
    public sealed class FloorDarkSettings {
        public const float DefaultDarkAlpha = 0.97f;
        public const float DefaultFadeSeconds = 0.3f;

        // 어두운 층 판의 알파. 거의 검정이라 0.97(윤곽 힌트 없음).
        public float darkAlpha = DefaultDarkAlpha;

        // 걷힌 층 판의 알파.
        public float litAlpha = 0f;

        // 완전히 어둠 <-> 완전히 밝음을 오가는 데 걸리는 시간(초, unscaled). 0 이하면 즉시.
        public float fadeSeconds = DefaultFadeSeconds;

        public float SafeDarkAlpha => Clamp01(darkAlpha);
        public float SafeLitAlpha => Clamp01(litAlpha);
        public float SafeFadeSeconds => float.IsNaN(fadeSeconds) || fadeSeconds < 0f ? 0f : fadeSeconds;

        public float TargetAlpha(bool lit) => lit ? SafeLitAlpha : SafeDarkAlpha;

        private static float Clamp01(float value) => float.IsNaN(value) ? 0f : value < 0f ? 0f : value > 1f ? 1f : value;
    }
}

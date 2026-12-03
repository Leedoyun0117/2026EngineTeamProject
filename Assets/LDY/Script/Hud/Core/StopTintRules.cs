using System;

namespace LDY.Hud.Core {
    // 멈춤 틴트의 세기 규칙. 틴트는 대상 그림 위에 약하게 얹히는 것이라 알파가 이 상한을 넘지 않는다(단색으로 덮지 않는다).
    public static class StopTintRules {
        public const float DefaultAlpha = 0.3f;
        public const float MaxAlpha = 0.6f;

        public static float Alpha(float requested) {
            if (float.IsNaN(requested))
                return DefaultAlpha;
            return Math.Max(0f, Math.Min(MaxAlpha, requested));
        }
    }
}

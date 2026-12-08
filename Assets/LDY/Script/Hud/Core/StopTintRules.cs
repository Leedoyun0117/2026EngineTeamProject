using System;

namespace LDY.Hud.Core {
    // 틴트는 그림 위에 약하게 얹는 용도라 알파 상한 제한(단색으로 덮지 않게)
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

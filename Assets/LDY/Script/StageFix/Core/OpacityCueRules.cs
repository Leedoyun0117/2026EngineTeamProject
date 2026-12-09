using System;

namespace LDY.StageFix.Core {
    // 하얀 하이라이트 대신 점선 테두리 하나로 "사용 가능" 표시
    public enum OpacityCue {
        None,
        Aimable, // 능력 보유 + 범위 안: 옅은 점선
        Aimed // R 조준된 묶음: 진한 점선 깜빡임
    }

    public static class OpacityCueRules {
        public const float AimableAlpha = 0.3f;
        public const float AimedMin = 0.55f;
        public const float AimedMax = 1f;
        public const float AimedBlinkHz = 2.2f;

        public static float Alpha(OpacityCue cue, float time) {
            switch (cue) {
                case OpacityCue.Aimable:
                    return AimableAlpha;
                case OpacityCue.Aimed:
                    var wave = 0.5 + 0.5 * Math.Sin(2.0 * Math.PI * AimedBlinkHz * time);
                    return (float)(AimedMin + (AimedMax - AimedMin) * wave);
                default:
                    return 0f;
            }
        }

        public static OpacityCue Max(OpacityCue a, OpacityCue b) => (int)a >= (int)b ? a : b;

        // 조준 우선, 그다음 범위 안
        public static OpacityCue Resolve(bool inRange, bool aimed) => aimed ? OpacityCue.Aimed : inRange ? OpacityCue.Aimable : OpacityCue.None;
    }
}

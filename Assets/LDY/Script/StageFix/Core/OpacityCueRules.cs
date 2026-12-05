using System;

namespace LDY.StageFix.Core {
    // 투명화 블록이 "쓸 수 있음"을 알리는 단계. 하얀 하이라이트 대신 점선 테두리 하나로 나타낸다.
    public enum OpacityCue {
        None,    // 표시 없음
        Aimable, // 투명화 능력을 들고 있고 범위 안: 옅은 점선 테두리
        Aimed    // R로 조준된 묶음: 진한 점선 테두리 깜빡임
    }

    public static class OpacityCueRules {
        public const float AimableAlpha = 0.3f;
        public const float AimedMin = 0.55f;
        public const float AimedMax = 1f;
        public const float AimedBlinkHz = 2.2f;

        // 단계에 따른 테두리 불투명도. None은 0.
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

        // 조준(선택)이 우선, 그다음 범위 안. 범위 밖이면 표시 없음.
        public static OpacityCue Resolve(bool inRange, bool aimed) => aimed ? OpacityCue.Aimed : inRange ? OpacityCue.Aimable : OpacityCue.None;
    }
}

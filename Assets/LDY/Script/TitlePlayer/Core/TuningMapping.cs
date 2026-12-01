namespace LDY.TitlePlayer.Core {
    // 스테이지 PlayerMoveSettings에서 뽑은 값. 상승 구간만 담는다.
    public readonly struct StageMoveValues {
        public StageMoveValues(float maxSpeed, float jumpVelocity, float riseGravity, float timeToApex) {
            MaxSpeed = maxSpeed;
            JumpVelocity = jumpVelocity;
            RiseGravity = riseGravity;
            TimeToApex = timeToApex;
        }

        public float MaxSpeed { get; }
        public float JumpVelocity { get; }
        public float RiseGravity { get; }
        public float TimeToApex { get; }
    }

    // 타이틀 모터(MotorRules)는 기본 중력 + gravityDelay 뒤 extraGravity 힘 + 누르는 시간 상한 모델이다.
    // 상승 구간이 같아지도록 옮긴다: 지연 0, 추가 중력 = (상승 중력 - 기본 중력) × 질량, 누르는 시간 = 정점 시간 + 한 스텝.
    public static class TuningMapping {
        public const float MinMoveSpeed = 1f;

        public static MotorTuning FromStage(StageMoveValues stage, float baseGravity, float mass, float step) =>
            new MotorTuning(
                Max(stage.MaxSpeed, MinMoveSpeed),
                Max(stage.JumpVelocity, 0f),
                Max(stage.TimeToApex + step, 0f),
                Max((stage.RiseGravity - baseGravity) * mass, 0f),
                0f);

        public static MotorTuning WithMoveSpeed(MotorTuning current, float moveSpeed) =>
            new MotorTuning(Max(moveSpeed, MinMoveSpeed), current.JumpSpeed, current.MaxJumpHoldTime,
                current.ExtraGravity, current.GravityDelay);

        // 끝까지 눌렀을 때의 정점 높이(연속 시간).
        public static float Apex(MotorTuning m, float baseGravity, float mass) {
            if (m.JumpSpeed <= 0f || baseGravity <= 0f || mass <= 0f)
                return 0f;

            var extra = baseGravity + m.ExtraGravity / mass;
            var hold = Max(m.MaxJumpHoldTime, 0f);
            var h = 0f;
            var v = m.JumpSpeed;
            var t = 0f;
            Rise(ref h, ref v, ref t, baseGravity, Min(Max(m.GravityDelay, 0f), hold));
            if (v > 0f)
                Rise(ref h, ref v, ref t, extra, hold);
            return h;
        }

        private static void Rise(ref float h, ref float v, ref float t, float g, float until) {
            var span = until - t;
            if (span <= 0f || v <= 0f)
                return;

            var stop = v / g;
            if (stop <= span) {
                h += v * v / (2f * g);
                v = 0f;
                t += stop;
                return;
            }

            h += v * span - 0.5f * g * span * span;
            v -= g * span;
            t = until;
        }

        private static float Max(float value, float min) => value < min ? min : value;
        private static float Min(float a, float b) => a < b ? a : b;
    }
}

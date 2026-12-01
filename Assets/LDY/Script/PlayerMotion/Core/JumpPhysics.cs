using System;

namespace LDY.PlayerMotion.Core {
    public readonly struct JumpLaunch {
        public JumpLaunch(float gravity, float velocity) {
            Gravity = gravity;
            Velocity = velocity;
        }

        public float Gravity { get; }
        public float Velocity { get; }
    }

    // 등가속 운동: h = v²/2g, t = v/g  →  g = 2h/t², v = 2h/t
    public static class JumpPhysics {
        public static JumpLaunch FromHeightAndTime(float height, float timeToApex) {
            if (height <= 0f || timeToApex <= 0f)
                return new JumpLaunch(0f, 0f);

            return new JumpLaunch(2f * height / (timeToApex * timeToApex), 2f * height / timeToApex);
        }

        public static float Height(float gravity, float velocity) =>
            gravity <= 0f ? 0f : velocity * velocity / (2f * gravity);

        public static float TimeToApex(float gravity, float velocity) =>
            gravity <= 0f ? 0f : velocity / gravity;

        // 고정 스텝 적분(속도 먼저, 위치 나중)은 최고점이 약 v·dt/2 낮아진다. 그만큼 시작 속도를 올린다.
        public static float StepCompensated(float velocity, float gravity, float dt) =>
            velocity + gravity * dt * 0.5f;

        // 최고점 근처 중력 약화로 더 올라가는 높이.
        public static float ApexBonus(float gravity, float apexSpeedThreshold, float apexGravityMultiplier) {
            if (gravity <= 0f || apexSpeedThreshold <= 0f || apexGravityMultiplier <= 0f)
                return 0f;

            var v2 = apexSpeedThreshold * apexSpeedThreshold;
            return v2 / (2f * gravity * apexGravityMultiplier) - v2 / (2f * gravity);
        }

        // 수평 최고 속도로 같은 높이에 착지할 때까지의 이동 거리(가속 시간 무시).
        public static float FlatJumpDistance(in MotionTuning t) {
            var launch = t.Launch;
            if (launch.Gravity <= 0f || t.FallGravityMultiplier <= 0f)
                return 0f;

            var height = launch.Velocity * launch.Velocity / (2f * launch.Gravity);
            var fallTime = (float)Math.Sqrt(2f * height / (launch.Gravity * t.FallGravityMultiplier));
            return t.MaxSpeed * (t.TimeToApex + fallTime);
        }
    }
}

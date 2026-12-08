namespace LDY.Hive.Core {
    public readonly struct OrbitTuning {
        public readonly float Radius; // 벌집 중심 기준 평균 반지름
        public readonly float RadiusSpread; // 마리별 반지름 편차 비율(0.3이면 ±30%)
        public readonly float AngularSpeed; // 평균 각속도(rad/s)
        public readonly float SpeedSpread; // 마리별 속도 편차 비율
        public readonly float FlipMinSeconds; // 방향 전환 간격 최소
        public readonly float FlipMaxSeconds; // 방향 전환 간격 최대
        public readonly float Squash; // 궤도 세로 비율(1 = 원, 작을수록 납작한 타원)
        public readonly float Smoothing; // 방향 전환 시 각속도 수렴 속도(클수록 급함)

        public OrbitTuning(float radius, float radiusSpread, float angularSpeed, float speedSpread,
            float flipMinSeconds, float flipMaxSeconds, float squash, float smoothing) {
            Radius = radius;
            RadiusSpread = radiusSpread;
            AngularSpeed = angularSpeed;
            SpeedSpread = speedSpread;
            FlipMinSeconds = flipMinSeconds;
            FlipMaxSeconds = flipMaxSeconds;
            Squash = squash;
            Smoothing = smoothing;
        }
    }

    // 장식 벌 궤도. 벌집 중심 기준 오프셋만 계산, 실제 비행은 호출부 몫
    // 마리마다 위상·반지름·속도가 다르고 가끔 방향 전환
    public struct OrbitBee {
        public float Angle;
        public float Radius;
        public float TargetSpeed; // 부호 포함 목표 각속도
        public float Speed;
        public float FlipTimer;

        // r1~r3는 0~1 난수. 시작 각도는 인덱스로 균등 분배해서 겹침 방지
        public static OrbitBee Create(int index, int count, in OrbitTuning tuning, float r1, float r2, float r3) {
            var n = count < 1 ? 1 : count;
            var direction = index % 2 == 0 ? 1f : -1f;
            var speed = tuning.AngularSpeed * (1f + (r3 * 2f - 1f) * tuning.SpeedSpread) * direction;
            return new OrbitBee {
                Angle = (float)(2.0 * System.Math.PI * index / n) + r1 * 0.5f,
                Radius = tuning.Radius * (1f + (r2 * 2f - 1f) * tuning.RadiusSpread),
                TargetSpeed = speed,
                Speed = speed,
                FlipTimer = tuning.FlipMinSeconds + r1 * (tuning.FlipMaxSeconds - tuning.FlipMinSeconds)
            };
        }

        // 방향 전환 시 다음 간격 결정용 0~1 난수
        public void Step(float deltaTime, in OrbitTuning tuning, float rand) {
            if (deltaTime <= 0f)
                return;

            FlipTimer -= deltaTime;
            if (FlipTimer <= 0f) {
                TargetSpeed = -TargetSpeed;
                FlipTimer = tuning.FlipMinSeconds + rand * (tuning.FlipMaxSeconds - tuning.FlipMinSeconds);
            }

            Speed += (TargetSpeed - Speed) * (1f - (float)System.Math.Exp(-tuning.Smoothing * deltaTime));
            Angle += Speed * deltaTime;
        }

        public float OffsetX => (float)System.Math.Cos(Angle) * Radius;

        public float OffsetY(in OrbitTuning tuning) => (float)System.Math.Sin(Angle) * Radius * tuning.Squash;
    }
}

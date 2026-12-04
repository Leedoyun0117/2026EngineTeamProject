namespace LDY.Hive.Core {
    public readonly struct OrbitTuning {
        public readonly float Radius;         // 벌집 중심에서 맴도는 평균 반지름
        public readonly float RadiusSpread;   // 마리마다 반지름이 평균에서 달라지는 비율(0.3이면 ±30%)
        public readonly float AngularSpeed;   // 평균 각속도(rad/s), 작을수록 느리다
        public readonly float SpeedSpread;    // 마리마다 속도가 달라지는 비율
        public readonly float FlipMinSeconds; // 맴도는 방향을 바꾸는 간격(최소)
        public readonly float FlipMaxSeconds; // 맴도는 방향을 바꾸는 간격(최대)
        public readonly float Squash;         // 궤도의 세로 비율(1이면 원, 작으면 납작한 타원)
        public readonly float Smoothing;      // 방향을 바꿀 때 각속도가 따라가는 속도(클수록 급하게)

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

    // 장식 벌 한 마리의 궤도. 벌집 중심에서의 오프셋만 계산하고, 실제로 어디로 날지는 호출한 쪽이 정한다.
    // 마리마다 위상(시작 각도)과 반지름, 속도가 다르고 가끔 방향을 바꾼다.
    public struct OrbitBee {
        public float Angle;
        public float Radius;
        public float TargetSpeed; // 부호 있는 각속도 목표(방향 포함)
        public float Speed;       // 현재 각속도
        public float FlipTimer;

        // r1~r3는 0~1 난수. 인덱스로 시작 각도를 고르게 나눠 서로 겹치지 않게 한다.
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

        // rand: 0~1 난수(방향을 바꿀 때 다음 간격을 정하는 데 쓴다)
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

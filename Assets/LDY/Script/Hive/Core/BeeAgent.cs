namespace LDY.Hive.Core {
    public struct BeeAgent {
        public float X;
        public float Y;
        public float VelocityX;
        public float VelocityY;
        public float WobblePhase; // 0~1, 벌마다 다르게 줘서 떼가 흩어져 보이게
    }

    public readonly struct BeeTuning {
        public readonly float Speed; // m/s
        public readonly float TurnRate; // 클수록 급하게 꺾음
        public readonly float WobbleSpeed; // m/s
        public readonly float WobbleHz;
        public readonly float ArriveRadius; // 이 거리 안에선 감속. 0이면 감속 없음

        public BeeTuning(float speed, float turnRate, float wobbleSpeed, float wobbleHz, float arriveRadius) {
            Speed = speed;
            TurnRate = turnRate;
            WobbleSpeed = wobbleSpeed;
            WobbleHz = wobbleHz;
            ArriveRadius = arriveRadius;
        }
    }

    // 물리 충돌 없는 벌 이동 1틱. 목표 방향 속도 + 옆 흔들림, 현재 속도가 거기로 수렴
    public static class BeeSteering {
        public static void Step(ref BeeAgent bee, float targetX, float targetY, float time, in BeeTuning tuning, float deltaTime) {
            if (deltaTime <= 0f)
                return;

            var dx = targetX - bee.X;
            var dy = targetY - bee.Y;
            var distance = (float)System.Math.Sqrt(dx * dx + dy * dy);
            var desiredX = 0f;
            var desiredY = 0f;
            if (distance > 0.0001f) {
                var speed = tuning.Speed;
                if (tuning.ArriveRadius > 0f && distance < tuning.ArriveRadius)
                    speed *= distance / tuning.ArriveRadius;

                var nx = dx / distance;
                var ny = dy / distance;
                var wobble = (float)System.Math.Sin((time * tuning.WobbleHz + bee.WobblePhase) * 2.0 * System.Math.PI) * tuning.WobbleSpeed;
                desiredX = nx * speed - ny * wobble;
                desiredY = ny * speed + nx * wobble;
            }

            var alpha = 1f - (float)System.Math.Exp(-tuning.TurnRate * deltaTime);
            bee.VelocityX += (desiredX - bee.VelocityX) * alpha;
            bee.VelocityY += (desiredY - bee.VelocityY) * alpha;
            bee.X += bee.VelocityX * deltaTime;
            bee.Y += bee.VelocityY * deltaTime;
        }
    }
}

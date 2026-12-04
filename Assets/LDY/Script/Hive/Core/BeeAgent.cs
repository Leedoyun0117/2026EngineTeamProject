namespace LDY.Hive.Core {
    public struct BeeAgent {
        public float X;
        public float Y;
        public float VelocityX;
        public float VelocityY;
        public float WobblePhase; // 0~1, 벌마다 달라 떼가 흩어져 보이게 한다
    }

    public readonly struct BeeTuning {
        public readonly float Speed;           // 최고 속도(m/s)
        public readonly float TurnRate;        // 방향을 바꾸는 반응 속도(클수록 급하게 꺾음)
        public readonly float WobbleSpeed;     // 옆으로 흔들리는 속도(m/s)
        public readonly float WobbleHz;        // 흔들리는 빈도
        public readonly float ArriveRadius;    // 목표에 이 거리 안이면 속도를 줄임. 0이면 줄이지 않음

        public BeeTuning(float speed, float turnRate, float wobbleSpeed, float wobbleHz, float arriveRadius) {
            Speed = speed;
            TurnRate = turnRate;
            WobbleSpeed = wobbleSpeed;
            WobbleHz = wobbleHz;
            ArriveRadius = arriveRadius;
        }
    }

    // 물리 충돌 없이 목표를 향해 날아가는 벌의 한 틱. 목표를 향한 속도에 옆으로 흔들림을 더하고 현재 속도가 거기에 따라간다.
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

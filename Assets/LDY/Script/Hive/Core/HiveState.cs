namespace LDY.Hive.Core {
    public enum HivePhase {
        Hanging,  // 로프 끝에 매달려 같이 흔들림. 플레이어가 닿으면 죽는다
        Falling,  // 로프에서 떨어져 수직으로 떨어지는 중(판정 없음)
        Grounded, // 바닥에 떨어져 그 자리에 남음. 벌이 계속 나온다. 벌집 자체의 판정은 없고 통과 가능
        Crushed   // 곰덫에 부서짐(끝). 모든 벌이 흩어져 사라지고 위협 없음
    }

    public enum SwarmMode {
        Orbit,   // 매달린 동안: 장식 벌이 벌집 주위를 느리게 맴돈다(무해)
        Follow,  // 낙하 중: 장식 벌이 벌집을 위로 흩어지듯 따라간다(무해)
        Chase,   // 바닥에 떨어진 뒤: 벌이 플레이어를 쫓는다(닿으면 죽음). 벌집에서 계속 나온다
        Scatter, // 곰덫에 부서진 뒤: 모든 벌이 짧게 흩어지며 사라진다(무해)
        None     // 벌 없음
    }

    public enum HiveEvent {
        None,
        Released // 이번 틱에 로프에서 떨어짐
    }

    public readonly struct HiveTuning {
        public readonly float FallSpeed;        // 로프 끝점 속도(m/s)가 이 값 이상이면 떨어짐
        public readonly float FallAngleDegrees; // 로프 각도(수직 기준 절대값)가 이 값 이상이면 떨어짐. 0이면 쓰지 않음
        public readonly float ArmDelay;         // 씬 시작 후 이 시간(초) 동안은 떨어짐 판정을 하지 않음(로프 안정화)
        public readonly float ConfirmTime;      // 기준을 이 시간(초) 연속으로 넘어야 떨어짐(잡음 방지)
        public readonly float ScatterSeconds;   // 곰덫에 부서진 뒤 벌이 흩어져 사라지는 시간(초)

        public HiveTuning(float fallSpeed, float fallAngleDegrees, float armDelay, float confirmTime, float scatterSeconds) {
            FallSpeed = fallSpeed;
            FallAngleDegrees = fallAngleDegrees;
            ArmDelay = armDelay;
            ConfirmTime = confirmTime;
            ScatterSeconds = scatterSeconds;
        }
    }

    // 떨어짐 판정. 속도 또는 각도 중 하나라도 기준 이상이면 true.
    public static class SwingFallRule {
        public static bool IsOver(float speed, float angleDegrees, in HiveTuning tuning) {
            if (tuning.FallSpeed > 0f && speed >= tuning.FallSpeed)
                return true;

            var angle = angleDegrees < 0f ? -angleDegrees : angleDegrees;
            return tuning.FallAngleDegrees > 0f && angle >= tuning.FallAngleDegrees;
        }
    }

    // 낙하 위치 규칙. 흔들리던 중이라도 로프 고정점의 x에 수직으로 떨어지고, 가로 속도는 0이다.
    public static class DropRule {
        public static float DropX(float anchorX) => anchorX;
        public const float HorizontalVelocity = 0f;
    }

    // 벌집 상태 전이. 매달림 -> 낙하 -> (바닥에 남음 | 곰덫에 부서짐). 바닥에 남은 벌집도 곰덫이 닿으면 부서진다.
    // 벌집을 없애는 방법은 곰덫뿐이다. 매달린 벌집만 플레이어를 죽이고, 해로운 벌은 바닥에 남은 뒤의 추격 벌뿐이다. 장식 벌은 언제나 무해하다.
    public sealed class HiveState {
        private readonly HiveTuning _tuning;
        private float _elapsed;
        private float _held;

        public HiveState(HiveTuning tuning) {
            _tuning = tuning;
        }

        public HivePhase Phase { get; private set; } = HivePhase.Hanging;
        public SwarmMode Swarm { get; private set; } = SwarmMode.Orbit;
        public float ScatterRemaining { get; private set; }

        // 곰덫이 부술 수 있는 때(ITrapVictim.CanBeCrushed): 떨어지는 중과 바닥에 남은 뒤. 매달려 있을 때는 닿을 일이 없다.
        public bool CanBeCrushed => Phase == HivePhase.Falling || Phase == HivePhase.Grounded;

        // 벌집 자체가 닿은 플레이어를 죽이는 때: 매달려 있는 동안만. 낙하 중, 바닥에 남은 뒤, 부서진 뒤에는 판정이 없다.
        public bool IsHiveLethal => Phase == HivePhase.Hanging;

        // 벌이 닿은 플레이어를 죽이는 때: 바닥에 남은 뒤의 추격 중에만.
        public bool AreBeesLethal => Swarm == SwarmMode.Chase;

        // 바닥에 남은 벌집은 벌을 계속 내보낸다.
        public bool EmitsBees => Phase == HivePhase.Grounded;

        // 곰덫에 부서진 뒤 벌이 흩어지는 진행(0~1). 흩어지는 중이 아니면 0.
        public float ScatterProgress {
            get {
                if (Swarm != SwarmMode.Scatter || _tuning.ScatterSeconds <= 0f)
                    return 0f;

                var done = 1f - ScatterRemaining / _tuning.ScatterSeconds;
                return done < 0f ? 0f : (done > 1f ? 1f : done);
            }
        }

        public HiveEvent Tick(float deltaTime, float tipSpeed, float angleDegrees) {
            if (deltaTime <= 0f)
                return HiveEvent.None;

            _elapsed += deltaTime;
            switch (Phase) {
                case HivePhase.Hanging:
                    return TickHanging(deltaTime, tipSpeed, angleDegrees);
                case HivePhase.Crushed:
                    if (Swarm == SwarmMode.Scatter) {
                        ScatterRemaining -= deltaTime;
                        if (ScatterRemaining <= 0f) {
                            ScatterRemaining = 0f;
                            Swarm = SwarmMode.None;
                        }
                    }

                    return HiveEvent.None;
                default:
                    return HiveEvent.None;
            }
        }

        // 곰덫이 닿음. 떨어지는 중이거나 바닥에 남은 벌집만 부서지고, 이미 부서졌거나 매달린 벌집은 false(중복 방지).
        public bool Crush() {
            if (!CanBeCrushed)
                return false;

            Phase = HivePhase.Crushed;
            ScatterRemaining = _tuning.ScatterSeconds;
            Swarm = ScatterRemaining > 0f ? SwarmMode.Scatter : SwarmMode.None;
            return true;
        }

        // 바닥에 닿음. 떨어지는 중일 때만. 벌집은 깨지지 않고 그 자리에 남고, 장식 벌이 추격 벌로 바뀐다.
        public bool LandOnGround() {
            if (Phase != HivePhase.Falling)
                return false;

            Phase = HivePhase.Grounded;
            Swarm = SwarmMode.Chase;
            return true;
        }

        private HiveEvent TickHanging(float deltaTime, float tipSpeed, float angleDegrees) {
            if (_elapsed < _tuning.ArmDelay || !SwingFallRule.IsOver(tipSpeed, angleDegrees, _tuning)) {
                _held = 0f;
                return HiveEvent.None;
            }

            _held += deltaTime;
            if (_held < _tuning.ConfirmTime)
                return HiveEvent.None;

            Phase = HivePhase.Falling;
            Swarm = SwarmMode.Follow;
            return HiveEvent.Released;
        }
    }

    // 바닥에 남은 벌집이 벌을 하나씩 내보내는 시계. 현재 수가 최대 수 미만일 때만 간격마다 1마리.
    public sealed class BeeSpawnClock {
        private readonly float _interval;
        private float _timer;

        public BeeSpawnClock(float interval) {
            _interval = interval < 0.01f ? 0.01f : interval;
        }

        // 이번 틱에 새로 내보낼 벌 수(0 또는 1). 최대 수에 닿으면 멈추고(시계도 쌓이지 않음), 자리가 나면 간격을 다시 센다.
        public int Step(float deltaTime, int currentCount, int maxCount) {
            if (deltaTime <= 0f || currentCount >= maxCount)
                return 0;

            _timer += deltaTime;
            if (_timer < _interval)
                return 0;

            _timer = 0f;
            return 1;
        }
    }
}

namespace LDY.Hive.Core {
    public enum HivePhase {
        Hanging, // 로프 끝에 매달려 같이 흔들림. 접촉 시 사망
        Falling, // 로프에서 떨어져 수직 낙하 중(판정 없음)
        Grounded, // 바닥에 남아 벌 계속 생성. 벌집 자체 판정 없음, 통과 가능
        Crushed // 곰덫에 파괴(종료). 벌 전부 흩어져 사라지고 위협 없음
    }

    public enum SwarmMode {
        Orbit, // 매달림: 장식 벌이 느리게 맴돎(무해)
        Follow, // 낙하: 장식 벌이 위로 흩어지듯 따라감(무해)
        Chase, // 바닥 이후: 플레이어 추격(접촉 사망), 벌집에서 계속 나옴
        Scatter, // 곰덫 파괴 후: 짧게 흩어지며 사라짐(무해)
        None
    }

    public enum HiveEvent {
        None,
        Released // 이번 틱에 로프에서 떨어짐
    }

    public readonly struct HiveTuning {
        public readonly float FallSpeed; // 로프 끝점 속도(m/s)가 이 이상이면 낙하
        public readonly float FallAngleDegrees; // 수직 기준 로프 각도가 이 이상이면 낙하. 0이면 미사용
        public readonly float ArmDelay; // 씬 시작 후 이 시간(초) 동안은 낙하 판정 안 함(로프 안정화 대기)
        public readonly float ConfirmTime; // 기준을 이 시간(초) 연속 넘어야 낙하(노이즈 방지)
        public readonly float ScatterSeconds; // 곰덫 파괴 후 벌 흩어짐 시간(초)

        public HiveTuning(float fallSpeed, float fallAngleDegrees, float armDelay, float confirmTime, float scatterSeconds) {
            FallSpeed = fallSpeed;
            FallAngleDegrees = fallAngleDegrees;
            ArmDelay = armDelay;
            ConfirmTime = confirmTime;
            ScatterSeconds = scatterSeconds;
        }
    }

    // 속도·각도 중 하나라도 기준 이상이면 true
    public static class SwingFallRule {
        public static bool IsOver(float speed, float angleDegrees, in HiveTuning tuning) {
            if (tuning.FallSpeed > 0f && speed >= tuning.FallSpeed)
                return true;

            var angle = angleDegrees < 0f ? -angleDegrees : angleDegrees;
            return tuning.FallAngleDegrees > 0f && angle >= tuning.FallAngleDegrees;
        }
    }

    // 흔들리던 중이어도 로프 고정점 x로 수직 낙하, 가로 속도 0
    public static class DropRule {
        public static float DropX(float anchorX) => anchorX;
        public const float HorizontalVelocity = 0f;
    }

    // 매달림 → 낙하 → (바닥 잔류 | 곰덫 파괴). 바닥에 남은 벌집도 곰덫 닿으면 파괴
    // 벌집 제거 수단은 곰덫뿐. 벌집이 죽이는 건 매달린 상태만, 해로운 벌은 바닥 이후 추격 벌뿐(장식 벌은 항상 무해)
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

        // 낙하 중·바닥 잔류만 파괴 가능. 매달려 있을 땐 닿을 일 없음
        public bool CanBeCrushed => Phase == HivePhase.Falling || Phase == HivePhase.Grounded;

        // 매달린 동안만. 낙하·바닥·파괴 후엔 판정 없음
        public bool IsHiveLethal => Phase == HivePhase.Hanging;

        // 바닥 이후 추격 중에만
        public bool AreBeesLethal => Swarm == SwarmMode.Chase;

        public bool EmitsBees => Phase == HivePhase.Grounded;

        // 흩어지는 중이 아니면 0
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

        // 낙하 중·바닥 잔류만 파괴. 이미 파괴됐거나 매달린 상태면 false(중복 방지)
        public bool Crush() {
            if (!CanBeCrushed)
                return false;

            Phase = HivePhase.Crushed;
            ScatterRemaining = _tuning.ScatterSeconds;
            Swarm = ScatterRemaining > 0f ? SwarmMode.Scatter : SwarmMode.None;
            return true;
        }

        // 낙하 중일 때만. 벌집은 안 깨지고 그 자리에 남고, 장식 벌이 추격 벌로 전환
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

    // 현재 수 < 최대 수일 때만 간격마다 1마리
    public sealed class BeeSpawnClock {
        private readonly float _interval;
        private float _timer;

        public BeeSpawnClock(float interval) {
            _interval = interval < 0.01f ? 0.01f : interval;
        }

        // 0 또는 1. 최대 수에 닿으면 정지(시계도 안 쌓임), 자리가 나면 간격 재카운트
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

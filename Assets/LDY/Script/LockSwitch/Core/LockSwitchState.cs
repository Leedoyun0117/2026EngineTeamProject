namespace LDY.LockSwitch.Core {
    public enum LockSwitchPhase {
        Off, // 수평 아님 or 아직 충분히 안 멈춤
        Lit, // 수평 + 설정 시간 동안 각도 변화 없음
        Pressed // 한 번 눌리면 래치(재시작 전까지 유지)
    }

    // "수평 고정 중에만 켜지는 스위치" 상태. 매 프레임 각도·경과 시간 입력
    // 점등 = 수평(허용 오차) && stillSeconds 동안 각도 변화 없음. 회전하며 수평을 스치는 순간은 정지 시간이 0이라 안 켜짐
    // 눌림은 래치라 이후 발판이 다시 돌거나 사라져도 유지
    public sealed class LockSwitchState {
        private bool _hasPrevious;
        private float _previous;

        public LockSwitchState(float toleranceDegrees = 3f, float stillSeconds = 0.2f, float motionEpsilonDegrees = 0.05f) {
            ToleranceDegrees = toleranceDegrees;
            StillSeconds = stillSeconds;
            MotionEpsilonDegrees = motionEpsilonDegrees;
        }

        public float ToleranceDegrees { get; }
        public float StillSeconds { get; }
        public float MotionEpsilonDegrees { get; }
        public float StillTime { get; private set; }
        public LockSwitchPhase Phase { get; private set; }
        public bool IsLit => Phase == LockSwitchPhase.Lit;
        public bool IsPressed => Phase == LockSwitchPhase.Pressed;

        // deltaTime 0 이하(정지·일시정지)면 시간·각도 비교 스킵. 단계 바뀌면 true
        public bool Tick(float angleDegrees, float deltaTime) {
            if (Phase == LockSwitchPhase.Pressed || deltaTime <= 0f) return false;

            if (!_hasPrevious || HorizontalRules.AngleGap(angleDegrees, _previous) > MotionEpsilonDegrees) StillTime = 0f;
            else StillTime += deltaTime;
            _hasPrevious = true;
            _previous = angleDegrees;

            var lit = HorizontalRules.IsHorizontal(angleDegrees, ToleranceDegrees) && StillTime >= StillSeconds;
            var next = lit ? LockSwitchPhase.Lit : LockSwitchPhase.Off;
            if (next == Phase) return false;
            Phase = next;
            return true;
        }

        // 점등 상태에서만 눌림
        public bool TryPress() {
            if (Phase != LockSwitchPhase.Lit) return false;
            Phase = LockSwitchPhase.Pressed;
            return true;
        }
    }
}

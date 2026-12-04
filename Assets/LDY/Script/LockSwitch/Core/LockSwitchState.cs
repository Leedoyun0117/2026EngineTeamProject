namespace LDY.LockSwitch.Core {
    public enum LockSwitchPhase {
        Off,     // 꺼짐: 발판이 수평이 아니거나 아직 충분히 멈추지 않았다
        Lit,     // 점등: 수평이고 설정 시간 동안 각도가 변하지 않았다
        Pressed  // 눌림: 한 번 눌리면 래치된다(재시작 전까지 유지)
    }

    // "수평으로 고정된 동안만 켜지는 스위치"의 순수 상태. 매 프레임 발판 각도와 경과 시간을 넣는다.
    // 점등 = 수평(허용 오차 안) && 각도 변화가 stillSeconds 동안 없음. 회전하며 수평을 지나가는 순간은 멈춘 시간이 0이라 켜지지 않는다.
    // 눌림은 래치라 이후 발판이 다시 돌거나 사라져도 되돌아가지 않는다.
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

        // 각도를 읽고 단계를 갱신한다. deltaTime이 0 이하(정지·일시정지)면 시간도 각도 비교도 건너뛴다. 단계가 바뀌면 true.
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

        // 점등 상태에서만 눌린다. 이미 눌렸거나 꺼져 있으면 false.
        public bool TryPress() {
            if (Phase != LockSwitchPhase.Lit) return false;
            Phase = LockSwitchPhase.Pressed;
            return true;
        }
    }
}

namespace LDY.ObjectAnim {
    public enum PressMode { Latch, Hold }

    public enum PressEdge { None, Pressed, Released }

    // 팀원 버튼 코드(HES ButtonParent·ButtonBox)와 같은 규칙으로 트리거 진입/이탈 추적
    // HES가 개수를 안 세서(진입 시 눌림, 이탈 시 해제 - 둘 이상 겹쳐도 첫 이탈에 풀림) 여기도 똑같이 맞춤
    public sealed class PressMirror {
        private readonly PressMode _mode;

        public PressMirror(PressMode mode) {
            _mode = mode;
        }

        public bool IsPressed { get; private set; }

        public PressEdge Enter() {
            if (IsPressed) return PressEdge.None;
            IsPressed = true;
            return PressEdge.Pressed;
        }

        public PressEdge Exit() {
            if (_mode == PressMode.Latch || !IsPressed) return PressEdge.None;
            IsPressed = false;
            return PressEdge.Released;
        }

        public static PressMode ModeOf(ObjectAnimKind kind) =>
            kind == ObjectAnimKind.PressLatch ? PressMode.Latch : PressMode.Hold;
    }
}

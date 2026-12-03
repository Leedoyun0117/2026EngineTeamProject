namespace LDY.ObjectAnim {
    public enum PressMode { Latch, Hold }

    public enum PressEdge { None, Pressed, Released }

    // 팀원 버튼 코드(HES ButtonParent·ButtonBox)가 보는 트리거 진입/이탈을 같은 규칙으로 따라가는 눌림 상태.
    // HES는 개수를 세지 않는다. 들어올 때 눌림, 나갈 때 해제(둘 이상 겹쳐도 첫 이탈에 풀림)라서 여기도 같게 센다.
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

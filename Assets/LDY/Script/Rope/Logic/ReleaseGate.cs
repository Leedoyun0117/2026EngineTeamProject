namespace LDY.Script {
    // 같은 F 입력이 잡기·놓기로 동시에 처리되는 것 방지용
    public sealed class ReleaseGate {
        private readonly float _minDelay;
        private int _grabFrame = int.MinValue;
        private float _grabTime = float.NegativeInfinity;

        public ReleaseGate(float minDelay) {
            _minDelay = minDelay < 0f ? 0f : minDelay;
        }

        public void MarkGrab(int frame, float time) {
            _grabFrame = frame;
            _grabTime = time;
        }

        // 잡은 프레임보다 뒤 + 최소 지연 경과일 때만 허용
        public bool Accepts(int pressFrame, float now) {
            return pressFrame > _grabFrame && now - _grabTime >= _minDelay;
        }
    }
}

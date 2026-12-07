namespace LDY.Ending.Core {
    // 길게 눌러 스킵. 엔딩 시작 시 이미 누르고 있던 키(점프 Space 등)로 바로 스킵되는 걸 막으려고
    // 한 번 뗀 뒤부터 카운트(무장). 중간에 떼면 처음부터
    public sealed class SkipHold {
        private readonly float _holdSeconds;

        public SkipHold(float holdSeconds, bool armed = false) {
            _holdSeconds = holdSeconds > 0f ? holdSeconds : 0f;
            Armed = armed;
        }

        public bool Armed { get; private set; }
        public float Held { get; private set; }
        public bool Triggered { get; private set; }

        // 화면 스킵 게이지용 0~1
        public float Progress => Triggered ? 1f : _holdSeconds <= 0f ? (Held > 0f ? 1f : 0f) : Clamp01(Held / _holdSeconds);

        // 스킵 확정된 틱에만 한 번 true
        public bool Tick(float deltaSeconds, bool pressed) {
            if (Triggered) return false;
            if (!pressed) {
                Armed = true;
                Held = 0f;
                return false;
            }

            if (!Armed) return false;
            Held += deltaSeconds > 0f ? deltaSeconds : 0f;
            if (Held < _holdSeconds) return false;
            Triggered = true;
            return true;
        }

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}

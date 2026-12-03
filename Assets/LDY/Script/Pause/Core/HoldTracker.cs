using System;

namespace LDY.Pause.Core {
    // 키를 일정 시간 눌러야 발동하는 길게 누르기 판정. 엔진을 모른다.
    // - 허용되지 않은 동안(메뉴가 열림 등) 눌린 키는 뗄 때까지 무시한다(닫는 순간 이미 누르고 있던 키로 발동하지 않게).
    // - 발동은 한 번만. 다시 하려면 키를 떼야 한다.
    public sealed class HoldTracker {
        private float _held;
        private bool _blocked;
        private bool _fired;

        public HoldTracker(float seconds) => Seconds = seconds;

        public float Seconds { get; set; }

        // 0..1. 누르는 중일 때만 0보다 크다.
        public float Progress => _held <= 0f ? 0f : Seconds <= 0f ? 1f : Math.Min(1f, _held / Seconds);
        public bool Holding => _held > 0f && !_fired;

        // 누른 시점부터 센 시간(초)
        public float HeldSeconds => _held;

        // 이번 프레임에 발동했으면 true(키를 뗄 때까지 다시 true가 되지 않는다)
        public bool Tick(bool down, bool allowed, float deltaSeconds) {
            if (!down) {
                Reset();
                _blocked = false;
                return false;
            }

            if (!allowed) {
                _blocked = true;
                _held = 0f;
                _fired = false;
                return false;
            }

            if (_blocked || _fired) return false;

            _held += Math.Max(0f, deltaSeconds);
            if (_held < Seconds) return false;

            _fired = true;
            return true;
        }

        public void Reset() {
            _held = 0f;
            _fired = false;
        }
    }
}

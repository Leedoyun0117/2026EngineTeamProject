using System;

namespace LDY.Pause.Core {
    // 길게 누르기 판정. 엔진 의존 없음
    // - 허용 안 될 때(메뉴 열림 등) 눌린 키는 뗄 때까지 무시. 메뉴 닫는 순간 이미 누르던 키로 발동 방지
    // - 발동은 1회. 재발동은 키를 뗀 뒤
    public sealed class HoldTracker {
        private float _held;
        private bool _blocked;
        private bool _fired;

        public HoldTracker(float seconds) => Seconds = seconds;

        public float Seconds { get; set; }

        public float Progress => _held <= 0f ? 0f : Seconds <= 0f ? 1f : Math.Min(1f, _held / Seconds);
        public bool Holding => _held > 0f && !_fired;

        public float HeldSeconds => _held;

        // 키를 뗄 때까지 다시 true 안 됨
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

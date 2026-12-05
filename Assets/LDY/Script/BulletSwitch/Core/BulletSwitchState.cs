using System;

namespace LDY.Cannonball.Core {
    // 포탄 스위치의 켜짐 상태. latch=true(기본)면 한 번 맞으면 계속 켜져 있다.
    // latch=false면 마지막으로 맞은 뒤 holdSeconds가 지나면 꺼진다(Tick으로 시간을 흘려 준다).
    public sealed class BulletSwitchState {
        private float _remaining;

        public BulletSwitchState(bool latch = true, float holdSeconds = 1f) {
            Latch = latch;
            HoldSeconds = Math.Max(0f, holdSeconds);
        }

        public bool Latch { get; }
        public float HoldSeconds { get; }
        public bool IsOn { get; private set; }

        // 포탄이 맞았다. 꺼짐 → 켜짐으로 바뀌면 true.
        public bool Hit() {
            _remaining = HoldSeconds;
            if (IsOn) return false;
            IsOn = true;
            return true;
        }

        // 시간 경과. 켜짐 → 꺼짐으로 바뀌면 true(래치면 절대 꺼지지 않는다).
        public bool Tick(float deltaTime) {
            if (!IsOn || Latch) return false;
            _remaining -= Math.Max(0f, deltaTime);
            if (_remaining > 0f) return false;
            IsOn = false;
            return true;
        }
    }
}

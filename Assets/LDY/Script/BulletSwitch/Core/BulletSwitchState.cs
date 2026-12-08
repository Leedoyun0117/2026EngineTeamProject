using System;

namespace LDY.Cannonball.Core {
    // latch=true(기본)면 한 번 맞으면 계속 켜짐
    // latch=false면 마지막 피격 후 holdSeconds 지나면 꺼짐(Tick으로 시간 진행)
    public sealed class BulletSwitchState {
        private float _remaining;

        public BulletSwitchState(bool latch = true, float holdSeconds = 1f) {
            Latch = latch;
            HoldSeconds = Math.Max(0f, holdSeconds);
        }

        public bool Latch { get; }
        public float HoldSeconds { get; }
        public bool IsOn { get; private set; }

        // 꺼짐 → 켜짐 전환 시 true
        public bool Hit() {
            _remaining = HoldSeconds;
            if (IsOn) return false;
            IsOn = true;
            return true;
        }

        // 켜짐 → 꺼짐 전환 시 true(래치면 절대 안 꺼짐)
        public bool Tick(float deltaTime) {
            if (!IsOn || Latch) return false;
            _remaining -= Math.Max(0f, deltaTime);
            if (_remaining > 0f) return false;
            IsOn = false;
            return true;
        }
    }
}

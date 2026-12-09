using LDY.Script;

namespace LDY.Hud {
    // 이미 다른 쪽(Alt 일시정지 등)이 멈춰 둔 상태면 걸지 않음. 해제 시점은 연출 순서가 결정
    public sealed class HitStopHold {
        public bool Active => TimeFreeze.Holds(this);

        public void Begin() {
            if (!TimeFreeze.IsFrozen)
                TimeFreeze.Hold(this);
        }

        public void End() {
            if (Active)
                TimeFreeze.Release(this);
        }
    }
}

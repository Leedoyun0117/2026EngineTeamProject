using LDY.Script;

namespace LDY.Hud {
    // 획득 히트스톱. 이미 다른 쪽(Alt 일시정지 등)이 멈춰 둔 상태면 걸지 않는다. 끝은 연출 순서가 정한다.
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

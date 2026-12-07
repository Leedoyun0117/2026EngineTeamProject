namespace LDY.Script {
    // 한 번에 줄 하나만 잡게 하는 슬롯 + 놓은 뒤 재잡기 쿨다운
    public sealed class HoldSlot {
        private float _blockedUntil;
        // 없으면 null
        private object _owner;

        // F 안내 UI가 "놓기"로 바꿀 때 읽음
        public bool IsHolding => _owner != null;

        // 이미 내가 소유자면 true
        public bool TryAcquire(object owner, float now) {
            if (owner == null)
                return false;

            if (_owner != null)
                return ReferenceEquals(_owner, owner);

            if (now < _blockedUntil)
                return false;

            _owner = owner;
            return true;
        }

        // 소유자만 해제. 해제 시 쿨다운 시작
        public void Release(object owner, float now, float cooldown) {
            if (owner == null || !ReferenceEquals(_owner, owner))
                return;

            _owner = null;
            _blockedUntil = now + cooldown;
        }
    }
}

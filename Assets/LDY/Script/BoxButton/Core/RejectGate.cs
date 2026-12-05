using System.Collections.Generic;

namespace LDY.BoxButton.Core {
    // 거절 반응 빈도 제한(순수). 같은 사람(id)은 cooldown초에 한 번까지만 반응한다. 계속 서 있어도, 내렸다 다시 올라와도 같다.
    public sealed class RejectGate {
        public const float DefaultCooldown = 1f;

        private readonly Dictionary<int, float> _last = new Dictionary<int, float>();

        public bool TryReact(int whoId, float now, float cooldown = DefaultCooldown) {
            if (_last.TryGetValue(whoId, out var last) && now - last < cooldown)
                return false;

            _last[whoId] = now;
            return true;
        }
    }
}

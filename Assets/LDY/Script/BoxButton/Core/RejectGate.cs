using System.Collections.Generic;

namespace LDY.BoxButton.Core {
    // 거절 반응 빈도 제한. 같은 id는 cooldown초에 1회 - 계속 서 있든 내렸다 다시 올라오든 동일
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

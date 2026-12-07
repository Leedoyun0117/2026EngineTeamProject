using System.Collections.Generic;

namespace LDY.Hud.Core {
    // timeScale 0 요청(Alt 일시정지, 히트스톱) 장부. 마지막 요청이 풀릴 때만 최초 값으로 복구
    // 서로의 0을 "원래 값"으로 저장해서 멈춘 채 남는 버그 방지
    public sealed class FreezeLedger {
        private readonly HashSet<object> _owners = new HashSet<object>();
        private float _base = 1f;

        public bool IsFrozen => _owners.Count > 0;

        public bool Holds(object owner) => _owners.Contains(owner);

        // 적용할 timeScale 반환
        public float Hold(object owner, float current) {
            if (_owners.Count == 0)
                _base = current;
            _owners.Add(owner);
            return 0f;
        }

        public float Release(object owner, float current) {
            if (!_owners.Remove(owner))
                return current;

            return _owners.Count == 0 ? _base : 0f;
        }

        public void Clear() => _owners.Clear();
    }
}

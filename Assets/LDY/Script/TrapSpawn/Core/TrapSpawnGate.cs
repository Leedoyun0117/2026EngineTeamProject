namespace LDY.TrapSpawn.Core {
    public enum SpawnVerdict {
        Spawn,
        TooSoon,   // 연타 방지 간격 안
        SpotTaken  // 같은 자리에 이미 곰덫이 있음
    }

    // 곰덫 생성 허용 판정. 개수 제한은 없고, 연타 간격과 같은 자리 중복만 막는다.
    public sealed class TrapSpawnGate {
        private readonly float _minInterval;
        private bool _hasSpawned;
        private float _lastTime;

        public TrapSpawnGate(float minInterval) {
            _minInterval = minInterval < 0f ? 0f : minInterval;
        }

        // Spawn을 돌려준 경우에만 시각을 기록한다(거절된 누름은 간격을 늘리지 않는다).
        public SpawnVerdict Evaluate(float now, bool spotTaken) {
            if (_hasSpawned && now - _lastTime < _minInterval)
                return SpawnVerdict.TooSoon;

            if (spotTaken)
                return SpawnVerdict.SpotTaken;

            _hasSpawned = true;
            _lastTime = now;
            return SpawnVerdict.Spawn;
        }
    }

    // 버튼 위에 있는 누르는 것들의 집합. 플레이어 콜라이더가 여러 개여도 "새로 눌림"은 비어 있다가 처음 들어올 때 한 번만.
    public sealed class PresserSet {
        private readonly System.Collections.Generic.HashSet<int> _ids = new System.Collections.Generic.HashSet<int>();

        public bool IsPressed => _ids.Count > 0;

        public bool Enter(int id) {
            var wasEmpty = _ids.Count == 0;
            return _ids.Add(id) && wasEmpty;
        }

        public bool Exit(int id) {
            return _ids.Remove(id) && _ids.Count == 0;
        }

        public void Clear() => _ids.Clear();
    }
}

namespace LDY.TrapSpawn.Core {
    // "같은 자리에 이미 있음" 판정. 생성 지점에서 반경 안에 있는 '작동 전' 곰덫만 거절 이유가 된다.
    // 이미 작동한 곰덫이나 끌려가 반경 밖으로 간 곰덫은 무시한다.
    public static class SpotRule {
        public const float DefaultRadius = 0.3f;

        public static bool Blocks(float distanceToSpot, bool trapIsArmed, float radius) {
            return trapIsArmed && distanceToSpot <= radius;
        }
    }
}

namespace LDY.TrapSpawn.Core {
    public enum SpawnVerdict {
        Spawn,
        TooSoon,   // 연타 방지 간격 안
        SpotTaken  // 같은 자리에 이미 곰덫이 있음
    }

    // 개수 제한 없음, 연타 간격·같은 자리 중복만 차단
    public sealed class TrapSpawnGate {
        private readonly float _minInterval;
        private bool _hasSpawned;
        private float _lastTime;

        public TrapSpawnGate(float minInterval) {
            _minInterval = minInterval < 0f ? 0f : minInterval;
        }

        // Spawn일 때만 시각 기록(거절된 누름은 간격을 안 늘림)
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

    // 플레이어 콜라이더가 여러 개여도 "새로 눌림"은 비어 있다가 처음 들어올 때 1회만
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
    // 생성 지점 반경 안의 '작동 전' 곰덫만 거절 사유
    // 작동한 곰덫·끌려가서 반경 밖에 있는 곰덫은 무시
    public static class SpotRule {
        public const float DefaultRadius = 0.3f;

        public static bool Blocks(float distanceToSpot, bool trapIsArmed, float radius) {
            return trapIsArmed && distanceToSpot <= radius;
        }
    }
}

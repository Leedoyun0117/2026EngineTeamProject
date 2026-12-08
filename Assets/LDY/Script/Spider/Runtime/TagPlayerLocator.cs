using LDY.PlayerLocate;
using UnityEngine;

namespace LDY.Spider {
    // 본체 판별은 PrimaryPlayerLocator. 플레이어 없을 때 매 물리 틱 씬 탐색 방지용 재탐색 간격
    public sealed class TagPlayerLocator : IPlayerLocator {
        private const float RetrySeconds = 0.5f;

        private Transform _player;
        private float _nextSearch;

        public bool TryGetX(out float x) {
            if (_player == null && Time.time >= _nextSearch) {
                _nextSearch = Time.time + RetrySeconds;
                var found = PrimaryPlayerLocator.Find();
                _player = found != null ? found.transform : null;
            }

            x = _player != null ? _player.position.x : 0f;
            return _player != null;
        }

        public bool TryGetPosition(out float x, out float y) {
            var found = TryGetX(out x);
            y = found ? _player.position.y : 0f;
            return found;
        }
    }
}

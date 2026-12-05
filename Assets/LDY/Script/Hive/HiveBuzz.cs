using LDY.Audio;
using LDY.Audio.Core;
using LDY.Hive.Core;
using LDY.PlayerLocate;
using UnityEngine;

namespace LDY.Hive {
    // 벌 소리 루프. HiveController가 Awake에서 런타임으로 붙인다(프리팹 수정 없음).
    // 벌 떼에 벌이 있는 동안 벌집 위치에서 울리고, 플레이어와 가까울수록 크고 MaxDistance 밖에서는 무음이다.
    // 벌집이 부서지거나 벌이 모두 사라지면 FadeOutSeconds 동안 줄어든다. 벌집이 파괴돼도 루프는 페이드를 마치고 스스로 없어진다.
    [DisallowMultipleComponent]
    public sealed class HiveBuzz : MonoBehaviour {
        private const float MaxDistance = 8f;
        private const float FadeInSeconds = 0.3f;
        private const float FadeOutSeconds = 0.3f;
        private const float PlayerRefreshSeconds = 0.5f;

        private HiveController _hive;
        private BeeSwarm _swarm;
        private SfxLoop _loop;
        private bool _unavailable;
        private Transform _player;
        private float _playerRefresh;

        public void Bind(HiveController hive, BeeSwarm swarm) {
            _hive = hive;
            _swarm = swarm;
        }

        private void LateUpdate() {
            if (_hive == null || _swarm == null)
                return;

            var active = _swarm.Count > 0 && _hive.Phase != HivePhase.Crushed;
            if (_loop == null) {
                if (!active || _unavailable)
                    return;

                _loop = SfxLoop.Create(SfxKey.BeeSwarm, this);
                if (_loop == null) {
                    _unavailable = true;
                    return;
                }

                _loop.FadeIn = FadeInSeconds;
                _loop.FadeOut = FadeOutSeconds;
            }

            var position = (Vector2)transform.position;
            _loop.transform.position = position;
            _loop.Active = active;
            var player = FindPlayer(Time.unscaledDeltaTime);
            _loop.Gain = player != null ? LoopGain.ByDistance(Vector2.Distance(position, player.position), MaxDistance) : 0f;
        }

        private Transform FindPlayer(float deltaTime) {
            _playerRefresh -= deltaTime;
            if (_player != null && _player.gameObject.activeInHierarchy)
                return _player;
            if (_playerRefresh > 0f)
                return null;

            _playerRefresh = PlayerRefreshSeconds;
            var found = PrimaryPlayerLocator.Find(this);
            _player = found != null ? found.transform : null;
            return _player;
        }

        private void OnDisable() {
            if (_loop != null)
                _loop.Active = false;
        }

        private void OnDestroy() {
            if (_loop != null)
                _loop.Release();
            _loop = null;
        }
    }
}

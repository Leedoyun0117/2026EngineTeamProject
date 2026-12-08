using System.Collections.Generic;
using LDY.Audio;
using LDY.Audio.Core;
using LDY.Cannonball.Core;
using UnityEngine;

namespace LDY.Cannonball {
    // 포탄(HES Bullet)이 닿으면 작동. 플레이어 접촉엔 무반응
    // 작동 시 door 오브젝트를 끄고 포탄 제거. latch=true(기본)면 유지
    // 팀원 Bullet·Switch·Cannon은 수정 없음(포탄은 타입 이름으로만 판별). 규칙은 BulletHitRules/BulletSwitchState
    // _isActive: 신호선·ObjectAnim(LeverSpriteDriver)이 레버와 같은 이름으로 읽으니 이름 바꾸지 말 것
    public sealed class BulletSwitch : MonoBehaviour {
        [SerializeField] private List<GameObject> door = new List<GameObject>();
        [SerializeField] private bool latch = true;
        [SerializeField] private float holdSeconds = 1f;

        private bool _isActive;
        private BulletSwitchState _state;

        public bool IsOn => _isActive;
        public IReadOnlyList<GameObject> Doors => door;

        private void Awake() {
            _state = new BulletSwitchState(latch, holdSeconds);
        }

        private void Update() {
            if (_state != null && _state.Tick(Time.deltaTime)) Apply();
        }

        private void OnTriggerEnter2D(Collider2D other) {
            if (_state == null || other == null) return;
            var bullet = FindBullet(other);
            if (bullet == null) return;

            Destroy(bullet);
            if (!_state.Hit()) return;
            SfxPlayer.Play(SfxKey.LeverSwitch);
            Apply();
        }

        // 없으면 null
        private static GameObject FindBullet(Collider2D other) {
            var names = new List<string>();
            GameObject withComponent = null;
            foreach (var b in other.GetComponentsInParent<MonoBehaviour>(true)) {
                if (b == null) continue;
                var typeName = b.GetType().FullName;
                names.Add(typeName);
                if (withComponent == null && typeName == BulletHitRules.BulletTypeName) withComponent = b.gameObject;
            }

            if (!BulletHitRules.IsBullet(other.tag, names)) return null;
            return withComponent != null ? withComponent : other.gameObject;
        }

        private void Apply() {
            _isActive = _state.IsOn;
            foreach (var target in door)
                if (target != null)
                    target.SetActive(!_isActive);
        }
    }
}

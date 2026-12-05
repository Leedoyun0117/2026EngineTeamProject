using System.Collections.Generic;
using LDY.Audio;
using LDY.Audio.Core;
using LDY.Cannonball.Core;
using UnityEngine;

namespace LDY.Cannonball {
    // 포탄(HES Bullet)이 트리거에 닿으면 작동하는 스위치. 플레이어가 닿아도 작동하지 않는다.
    // 작동하면 door에 담긴 오브젝트를 끄고, 맞은 포탄은 없앤다. latch=true(기본)면 한 번 켜지면 유지한다.
    // 팀원 Bullet·Switch·Cannon은 건드리지 않는다(포탄은 타입 이름 문자열로만 알아본다). 규칙은 BulletHitRules/BulletSwitchState(Core).
    // _isActive: 신호선·ObjectAnim(LeverSpriteDriver)이 레버와 같은 이름으로 읽는다.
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

        // 부딪힌 콜라이더에서 포탄 오브젝트를 찾는다(없으면 null).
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

using LDY.Script;
using UnityEngine;

namespace LDY.ObjectAnim {
    // SetActive 꺼짐(OnDisable) → 분리된 효과 오브젝트가 disappear 재생
    // 켜짐(OnEnable) → 자기 렌더러로 appear 재생. 스프라이트만 교체, color 미사용
    public sealed class VisibilityFxDriver : MonoBehaviour {
        private readonly SpriteFramePlayer _player = new SpriteFramePlayer();

        private SpriteRenderer _renderer;
        private VisibilityMirror _mirror;
        private PlayerAnimClip _on;
        private PlayerAnimClip _appear;
        private PlayerAnimClip _disappear;
        private bool _ready;
        private bool _ranUpdate;
        private bool _appearing;

        public void Configure(SpriteRenderer target, PlayerAnimClip on, PlayerAnimClip appear, PlayerAnimClip disappear,
            bool attachedActive) {
            _renderer = target;
            _on = on;
            _appear = ClipFrameGuard.For(appear, target.drawMode);
            _disappear = disappear;
            _mirror = new VisibilityMirror(attachedActive);
            _ready = true;

            // 켜진 채 부착하면 AddComponent 안의 OnEnable이 준비 전이라 스킵됨 → 첫 활성화를 여기서 처리
            if (attachedActive)
                _mirror.OnEnabled();
        }

        private void OnEnable() {
            if (!_ready) return;
            if (_mirror.OnEnabled() != VisibilityAction.PlayAppear || _appear == null) return;

            _appearing = true;
            _player.Play(_appear);
            Show();
        }

        private void OnDisable() {
            if (!_ready) return;
            _appearing = false;
            var action = _mirror.OnDisabled(gameObject.scene.isLoaded, ObjectAnimInstaller.Quitting, _ranUpdate);
            if (action == VisibilityAction.PlayDisappear && _disappear != null)
                OneShotSpriteFx.Spawn(_renderer, _disappear, gameObject.scene);

            RestoreOnSprite();
        }

        private void Update() {
            if (!_ready) return;
            _ranUpdate = true;
            if (!_appearing) return;

            _player.Tick(Time.deltaTime, 1f);
            if (_player.Finished) {
                _appearing = false;
                RestoreOnSprite();
                return;
            }

            Show();
        }

        private void Show() {
            var sprite = _player.Sprite;
            if (_renderer != null && _renderer.sprite != sprite)
                _renderer.sprite = sprite;
        }

        private void RestoreOnSprite() {
            if (_renderer != null && _on != null && _on.frames[0] != null)
                _renderer.sprite = _on.frames[0];
        }
    }
}

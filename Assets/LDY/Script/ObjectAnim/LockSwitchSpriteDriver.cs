using LDY.LockSwitch;
using LDY.LockSwitch.Core;
using LDY.Script;
using UnityEngine;

namespace LDY.ObjectAnim {
    // 스위치 Phase(꺼짐/점등/눌림) → off / lit(반복) / pressed 태그 재생
    // 스프라이트만 교체, color 미사용. 그림 연결되면 임시 램프 표시 숨김
    public sealed class LockSwitchSpriteDriver : MonoBehaviour {
        private readonly SpriteFramePlayer _player = new SpriteFramePlayer();

        private SpriteRenderer _renderer;
        private HorizontalLockSwitch _switch;
        private PlayerAnimClip _off;
        private PlayerAnimClip _lit;
        private PlayerAnimClip _pressed;
        private LockSwitchPhase _shown;
        private bool _ready;

        public void Configure(SpriteRenderer target, HorizontalLockSwitch lockSwitch, PlayerAnimClip off, PlayerAnimClip lit,
            PlayerAnimClip pressed) {
            _renderer = target;
            _switch = lockSwitch;
            _off = off;
            _lit = lit;
            _pressed = pressed;
            _switch.UseExternalArt();
            _ready = true;
            Play(_switch.Phase);
        }

        private void Update() {
            if (!_ready || _switch == null) return;
            if (_switch.Phase != _shown) Play(_switch.Phase);
            _player.Tick(Time.deltaTime, 1f);
            Show();
        }

        private void Play(LockSwitchPhase phase) {
            _shown = phase;
            _player.Play(phase == LockSwitchPhase.Pressed ? _pressed : phase == LockSwitchPhase.Lit ? _lit : _off);
            Show();
        }

        private void Show() {
            var sprite = _player.Sprite;
            if (_renderer != null && sprite != null && _renderer.sprite != sprite)
                _renderer.sprite = sprite;
        }
    }
}

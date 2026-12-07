using LDY.Audio;
using LDY.Audio.Core;
using LDY.BoxButton;
using LDY.Script;
using UnityEngine;

namespace LDY.ObjectAnim {
    // 팀원 버튼 컴포넌트와 같은 오브젝트에 런타임 부착, 같은 트리거 메시지·태그 조건으로 진입/이탈 추적
    // 스프라이트만 교체, color는 손대지 않음
    // (RangeLighttingSkill_HTY가 매 프레임 color 덮어씀)
    // PlaysPressSfx 규칙이면 팀원 코드에 SFX가 없어서 HES NormalButton처럼 진입·이탈마다 버튼 소리 대신 재생
    public sealed class PressSpriteDriver : MonoBehaviour {
        private readonly SpriteFramePlayer _player = new SpriteFramePlayer();

        private SpriteRenderer _renderer;
        private ObjectAnimRule _rule;
        private PressMirror _mirror;
        private PlayerAnimClip _idle;
        private PlayerAnimClip _pressed;
        private bool _ready;

        public bool IsPressed => _mirror != null && _mirror.IsPressed;

        public void Configure(SpriteRenderer target, ObjectAnimRule rule, PlayerAnimClip idle, PlayerAnimClip pressed) {
            _renderer = target;
            _rule = rule;
            _idle = idle;
            _pressed = pressed;
            var mode = PressMirror.ModeOf(rule.Kind);
            if (rule.TriggerTag == ObjectAnimRules.BoxOnlyTrigger && TryGetComponent<BoxOnlyButton>(out var boxButton))
                mode = boxButton.Latch ? PressMode.Latch : PressMode.Hold;
            _mirror = new PressMirror(mode);

            // idle 반복 Animator가 스프라이트를 덮어써서 끄고 같은 idle을 여기서 재생
            if (TryGetComponent<Animator>(out var animator))
                animator.enabled = false;

            _ready = true;
            Play(_idle);
        }

        private void OnTriggerEnter2D(Collider2D other) {
            if (!_ready || !Accepts(other)) return;
            var edge = _mirror.Enter();
            Apply(edge);
            if (_rule.PlaysPressSfx) SfxPlayer.Play(SfxKey.ButtonPress);
            ObjectAnimDbg.LogEdge(this, _rule, "밟힘", other, edge);
        }

        private void OnTriggerExit2D(Collider2D other) {
            if (!_ready || !Accepts(other)) return;
            var edge = _mirror.Exit();
            Apply(edge);
            if (_rule.PlaysPressSfx) SfxPlayer.Play(SfxKey.ButtonPress);
            ObjectAnimDbg.LogEdge(this, _rule, "뗌", other, edge);
        }

        private bool Accepts(Collider2D other) {
            if (string.IsNullOrEmpty(_rule.TriggerTag)) return true;
            if (_rule.TriggerTag == ObjectAnimRules.BoxOnlyTrigger) return BoxOnlyButton.Accepts(other, out _);
            return other.CompareTag(_rule.TriggerTag);
        }

        private void Apply(PressEdge edge) {
            if (edge == PressEdge.Pressed) Play(_pressed);
            else if (edge == PressEdge.Released) Play(_idle);
        }

        private void Update() {
            if (!_ready) return;
            _player.Tick(Time.deltaTime, 1f);
            Show();
        }

        private void Play(PlayerAnimClip clip) {
            _player.Play(clip);
            Show();
        }

        private void Show() {
            var sprite = _player.Sprite;
            if (_renderer != null && sprite != null && _renderer.sprite != sprite)
                _renderer.sprite = sprite;
        }
    }
}

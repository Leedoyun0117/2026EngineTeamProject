using LDY.Script;
using UnityEngine;

namespace LDY.ObjectAnim {
    // 상태 없는 이벤트형 레버(HES For2_2.Switch, For2_1.Switch)의 그림. 같은 오브젝트에 런타임으로 붙어 같은 트리거 메시지를 받고,
    // 플레이어가 닿으면 on 그림을 PulseSeconds 동안 보였다가 off로 돌아온다. 팀원 코드는 읽지도 부르지도 않는다(트리거 미러링).
    // 스프라이트만 바꾸고 color는 건드리지 않는다.
    public sealed class PulseSpriteDriver : MonoBehaviour {
        private readonly SpriteFramePlayer _player = new SpriteFramePlayer();

        private SpriteRenderer _renderer;
        private ObjectAnimRule _rule;
        private PulseTimer _timer;
        private PlayerAnimClip _off;
        private PlayerAnimClip _on;
        private bool _ready;

        public bool IsOn => _timer != null && _timer.IsOn;

        public void Configure(SpriteRenderer target, ObjectAnimRule rule, PlayerAnimClip off, PlayerAnimClip on) {
            _renderer = target;
            _rule = rule;
            _off = off;
            _on = on;
            _timer = new PulseTimer(rule.PulseSeconds);
            _ready = true;
            Play(_off);
        }

        private void OnTriggerEnter2D(Collider2D other) {
            if (!_ready || !Accepts(other)) return;
            if (_timer.Trigger() == PulseChange.TurnedOn) Play(_on);
        }

        private void Update() {
            if (!_ready) return;
            if (_timer.Tick(Time.deltaTime) == PulseChange.TurnedOff) Play(_off);
            _player.Tick(Time.deltaTime, 1f);
            Show();
        }

        private bool Accepts(Collider2D other) => string.IsNullOrEmpty(_rule.TriggerTag) || other.CompareTag(_rule.TriggerTag);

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

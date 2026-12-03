using System;
using LDY.Hud.Adapters;
using LDY.Script;
using UnityEngine;

namespace LDY.ObjectAnim {
    // 레버 그림을 켜짐 상태(off/on)에 맞춘다. 팀원 Switch와 같은 오브젝트에 런타임으로 붙는다.
    // 기본은 Switch의 private bool _isActive를 읽는 것이고, 필드를 못 찾거나 읽다 실패하면 이 레버만 트리거 미러링으로 바꾼다.
    // 스프라이트만 바꾸고 color는 건드리지 않는다.
    public sealed class LeverSpriteDriver : MonoBehaviour {
        private const string FieldName = "_isActive";

        private static PrivateField<bool> _field;
        private static Type _fieldOwner;
        private static bool _warned;

        private readonly SpriteFramePlayer _player = new SpriteFramePlayer();

        private SpriteRenderer _renderer;
        private ObjectAnimRule _rule;
        private Component _switch;
        private PrivateField<bool> _reader;
        private LeverTracker _tracker;
        private PlayerAnimClip _off;
        private PlayerAnimClip _on;
        private bool _ready;

        public LeverSource Source => _tracker != null ? _tracker.Source : LeverSource.Mirror;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() {
            _field = null;
            _fieldOwner = null;
            _warned = false;
        }

        public void Configure(SpriteRenderer target, ObjectAnimRule rule, Component switchComponent, PlayerAnimClip off,
            PlayerAnimClip on) {
            _renderer = target;
            _rule = rule;
            _switch = switchComponent;
            _off = off;
            _on = on;

            var field = FindField(switchComponent.GetType());
            var initial = false;
            _reader = field;
            var readable = field != null && TryRead(field, out initial);
            _tracker = new LeverTracker(readable, readable && initial);
            if (!readable)
                Warn(field == null
                    ? $"{switchComponent.GetType().FullName}.{FieldName}(bool)를 찾지 못해 레버를 트리거 미러링으로 따라감"
                    : "레버 상태를 처음부터 읽지 못해 트리거 미러링으로 따라감");

            _ready = true;
            Play(_tracker.IsOn);
        }

        private void OnTriggerEnter2D(Collider2D other) {
            if (!_ready || !Accepts(other)) return;
            Apply(_tracker.Entered());
        }

        private void Update() {
            if (!_ready) return;
            if (_tracker.Source == LeverSource.Reflection && _switch != null) {
                if (TryRead(_reader, out var isOn)) {
                    Apply(_tracker.Observe(isOn));
                }
                else {
                    _tracker.FallBackToMirror();
                    Warn("레버 상태 읽기에 실패해 트리거 미러링으로 전환");
                }
            }

            _player.Tick(Time.deltaTime, 1f);
            Show();
        }

        private bool Accepts(Collider2D other) => string.IsNullOrEmpty(_rule.TriggerTag) || other.CompareTag(_rule.TriggerTag);

        private void Apply(LeverChange change) {
            if (change != LeverChange.None) Play(_tracker.IsOn);
        }

        private void Play(bool isOn) {
            _player.Play(isOn ? _on : _off);
            Show();
        }

        private void Show() {
            var sprite = _player.Sprite;
            if (_renderer != null && sprite != null && _renderer.sprite != sprite)
                _renderer.sprite = sprite;
        }

        // 타입마다 한 번만 찾는다. 못 찾으면 null(레버는 미러링).
        private static PrivateField<bool> FindField(Type owner) {
            if (_fieldOwner != owner) {
                _fieldOwner = owner;
                _field = PrivateField<bool>.Find(owner, FieldName);
            }

            return _field;
        }

        private bool TryRead(PrivateField<bool> field, out bool value) {
            value = false;
            try {
                value = field.Read(_switch);
                return true;
            }
            catch (Exception) {
                return false;
            }
        }

        private static void Warn(string message) {
            if (_warned) return;
            _warned = true;
            Debug.LogWarning("[ObjectAnim] " + message);
        }
    }
}

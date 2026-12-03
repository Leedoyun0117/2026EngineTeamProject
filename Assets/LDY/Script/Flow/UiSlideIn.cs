using System;
using LDY.Flow.Core;
using UnityEngine;

namespace LDY.Flow {
    // 창이 위에서 아래로 내려오는 움직임의 전역 값. FlowBootstrap이 FlowSettings에서 채운다.
    public static class UiMotion {
        public const float DefaultSeconds = 0.15f;
        public const float DefaultPixels = 24f;

        public static float Seconds { get; private set; } = DefaultSeconds;
        public static float Pixels { get; private set; } = DefaultPixels;

        public static void Configure(float seconds, float pixels) {
            Seconds = Mathf.Max(0f, seconds);
            Pixels = Mathf.Max(0f, pixels);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Configure(DefaultSeconds, DefaultPixels);
    }

    // 창 오브젝트에 붙이면 켜질 때마다(SetActive(true), 부모 캔버스가 켜질 때 포함) 위에서 아래로 내려온다.
    // 시간은 unscaled라 timeScale 0인 일시정지 중에도 움직이고, 위치는 항상 정수 캔버스 픽셀이다.
    // 이미 켜져 있는 창에 SetActive(true)를 또 불러도 다시 내려오지 않는다. 끄면 제자리로 돌려 놓는다.
    // 사라질 때는 움직임 없이 즉시 닫는다(닫는 즉시 정지·입력 잠금이 풀려야 해서).
    [DisallowMultipleComponent]
    public sealed class UiSlideIn : MonoBehaviour {
        private RectTransform _rect;
        private Vector2 _rest;
        private bool _hasRest;
        private bool _playing;
        private float _elapsed;
        private bool _exiting;
        private Action _onExitDone;

        public bool IsExiting => _exiting;

        // 올라가며 닫히는 움직임(도착 노드 창만 부른다). 끝나면 onDone을 부르고, 닫는 일(SetActive(false))은 부른 쪽이 한다.
        // 다른 창은 이걸 부르지 않으므로 기존처럼 즉시 닫힌다. 움직임이 꺼져 있으면(0초·0픽셀) 바로 onDone.
        public void PlayExit(Action onDone) {
            _playing = false;
            if (!isActiveAndEnabled || UiSlideMath.IsDone(0f, UiMotion.Seconds) || UiMotion.Pixels <= 0f) {
                onDone?.Invoke();
                return;
            }

            _exiting = true;
            _elapsed = 0f;
            _onExitDone = onDone;
            Apply();
        }

        private void OnEnable() {
            _exiting = false;
            _onExitDone = null;
            if (_rect == null) _rect = (RectTransform)transform;
            if (!_hasRest) {
                _rest = _rect.anchoredPosition;
                _hasRest = true;
            }

            _elapsed = 0f;
            _playing = !UiSlideMath.IsDone(0f, UiMotion.Seconds) && UiMotion.Pixels > 0f;
            Apply();
        }

        private void OnDisable() {
            _playing = false;
            _exiting = false;
            _onExitDone = null;
            if (_hasRest) _rect.anchoredPosition = _rest;
        }

        private void Update() {
            if (_exiting) {
                _elapsed += Time.unscaledDeltaTime;
                Apply();
                if (!UiSlideMath.IsDone(_elapsed, UiMotion.Seconds)) return;
                var done = _onExitDone;
                _exiting = false;
                _onExitDone = null;
                done?.Invoke();
                return;
            }

            if (!_playing) return;
            _elapsed += Time.unscaledDeltaTime;
            if (UiSlideMath.IsDone(_elapsed, UiMotion.Seconds)) _playing = false;
            Apply();
        }

        private void Apply() {
            var offset = _exiting
                ? UiSlideMath.ExitOffset(_elapsed, UiMotion.Seconds, UiMotion.Pixels)
                : _playing ? UiSlideMath.Offset(_elapsed, UiMotion.Seconds, UiMotion.Pixels) : 0f;
            _rect.anchoredPosition = _rest + new Vector2(0f, offset);
        }
    }
}

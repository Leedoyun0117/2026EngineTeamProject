using System;
using LDY.Flow.Core;
using UnityEngine;

namespace LDY.Flow {
    // 위→아래 등장 모션 전역 값. FlowBootstrap이 FlowSettings에서 채움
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

    // 켜질 때마다(SetActive(true), 부모 캔버스 활성 포함) 위에서 내려옴
    // unscaled라 일시정지(timeScale 0) 중에도 움직임, 위치는 항상 정수 캔버스 px
    // 이미 켜진 창에 SetActive(true)를 다시 불러도 재생 안 함. 끄면 제자리로 복귀
    // 닫을 땐 즉시 정지·입력 잠금이 풀려야 해서 모션 없이 바로 닫음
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

        // 올라가며 닫히는 모션(도착 노드 창 전용). 끝나면 onDone 호출, SetActive(false)는 호출부 몫
        // 다른 창은 안 부르니 기존처럼 즉시 닫힘. 모션 꺼져 있으면(0초·0px) 바로 onDone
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

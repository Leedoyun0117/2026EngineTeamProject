using LDY.Flow.Core;
using UnityEngine;
using UnityEngine.UI;

namespace LDY.Flow {
    // 화면 전체가 짧게 하얗게 번쩍인다. 맨 위 오버레이(로딩 창 1000, TV 2000보다 위, ScreenSpaceOverlay라 CRT 후처리를 받지 않는다).
    // Rise(짧게) → 정점에서 머무름(Holding: 이 동안 씬을 활성화한다) → Release → 시간 기준으로 줄어든다. 시간은 unscaled.
    // 프레임이 멈추는 일(씬 활성화)에 알파가 휘둘리지 않게 두 가지를 지킨다.
    // 1) 정점에 머무는 동안은 시간을 세지 않는다(알파 1 고정).
    // 2) Release 뒤 첫 프레임은 시간을 진행하지 않는다. 호출한 쪽은 새 장면이 실제로 그려진 뒤(WaitForEndOfFrame 이후)에 Release하고,
    //    줄어듦은 그다음 프레임부터 정상 프레임 시간으로 흐른다. 그래서 정지 직후 알파가 한 번에 뚝 떨어지지 않는다.
    public sealed class ScreenFlash : MonoBehaviour {
        private const int SortingOrder = 2050;

        // 어떤 프레임이 유난히 길어도 한 프레임에 진행할 최대 시간(초)
        private const float MaxStep = 0.05f;

        private enum Phase {
            Idle,
            Rising,
            Holding,
            Falling
        }

        private GameObject _root;
        private Image _image;
        private Color _color = Color.white;
        private Phase _phase;
        private float _elapsed;
        private float _riseSeconds;
        private float _fallSeconds;
        private bool _skipNextStep;
        private int _frames;
        private float _phaseStartedAt;

        // 가장 밝은 상태에 도달했다(Release 전까지 유지). 줄어드는 중이거나 끝났으면 false
        public bool AtPeak => _phase == Phase.Holding;

        // 올라가는 중이거나 머무는 중이거나 줄어드는 중이다
        public bool IsActive => _phase != Phase.Idle;

        public void Build(Color color) {
            _color = new Color(color.r, color.g, color.b, 1f); // 알파는 곡선이 정한다
            var canvas = UiFactory.CreateCanvas("FlashCanvas", SortingOrder, transform);
            _root = canvas.gameObject;
            _image = new GameObject("Flash", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            _image.transform.SetParent(canvas.transform, false);
            _image.sprite = null;
            _image.color = new Color(_color.r, _color.g, _color.b, 0f);
            _image.raycastTarget = true; // 번쩍이는 동안 뒤의 UI가 눌리지 않게
            UiFactory.Stretch(_image.rectTransform); // 캔버스(=화면 전체, 레터박스 포함)를 가장자리까지 덮는다
            _root.SetActive(false);
        }

        // 총 길이(초) 기준으로 올라가는 구간과 줄어드는 구간을 나눠 시작한다.
        public void Rise(float totalSeconds) {
            if (_root == null) return;
            _riseSeconds = FlashCurve.RiseSeconds(totalSeconds);
            _fallSeconds = FlashCurve.FallSeconds(totalSeconds);
            _elapsed = 0f;
            _frames = 0;
            _skipNextStep = false;
            _phaseStartedAt = Time.realtimeSinceStartup;
            _phase = Phase.Rising;
            _root.SetActive(true);
            FlowDbg.Log($"번쩍임 Rise 시작 rise={_riseSeconds:0.000}s, fall={_fallSeconds:0.000}s");
            Advance(0f);
        }

        // 가장 밝은 채로 머물던 것을 끝내고 줄어들기 시작한다. 새 장면이 그려진 뒤에 부른다.
        public void Release() {
            if (_phase != Phase.Holding && _phase != Phase.Rising) return;
            FlowDbg.Log($"번쩍임 정점 유지 {_frames}프레임 / {Time.realtimeSinceStartup - _phaseStartedAt:0.000}s(실시간) → 하강 시작 alpha=1.00");
            _phase = Phase.Falling;
            _elapsed = 0f;
            _frames = 0;
            _skipNextStep = true;
            _phaseStartedAt = Time.realtimeSinceStartup;
            Advance(0f);
        }

        // 연출 없이 즉시 치운다(씬 정리·오류 경로)
        public void Cancel() {
            _phase = Phase.Idle;
            if (_root != null) _root.SetActive(false);
        }

        private void Update() {
            if (_phase == Phase.Idle) return;
            _frames++;
            var step = _skipNextStep ? 0f : Mathf.Min(Time.unscaledDeltaTime, MaxStep);
            _skipNextStep = false;
            Advance(step);
        }

        private void Advance(float step) {
            _elapsed += step;
            switch (_phase) {
                case Phase.Rising:
                    SetAlpha(FlashCurve.RiseAlpha(_elapsed, _riseSeconds));
                    if (FlashCurve.IsDone(_elapsed, _riseSeconds)) {
                        FlowDbg.Log($"번쩍임 상승 끝 alpha=1.00, {_frames}프레임 / {Time.realtimeSinceStartup - _phaseStartedAt:0.000}s(실시간)");
                        _phase = Phase.Holding;
                        _frames = 0;
                        _phaseStartedAt = Time.realtimeSinceStartup;
                    }

                    break;
                case Phase.Holding:
                    SetAlpha(1f);
                    break;
                case Phase.Falling:
                    SetAlpha(FlashCurve.FallAlpha(_elapsed, _fallSeconds));
                    if (FlashCurve.IsDone(_elapsed, _fallSeconds)) {
                        FlowDbg.Log($"번쩍임 하강 끝 alpha=0.00, {_frames}프레임 / {Time.realtimeSinceStartup - _phaseStartedAt:0.000}s(실시간)");
                        Cancel();
                    }

                    break;
            }
        }

        private void SetAlpha(float alpha) => _image.color = new Color(_color.r, _color.g, _color.b, alpha);
    }
}

using LDY.Flow.Core;
using UnityEngine;
using UnityEngine.UI;

namespace LDY.Flow {
    // 화면 전체 흰 번쩍임. 최상단 오버레이(로딩 창 1000·TV 2000 위, ScreenSpaceOverlay라 CRT 미적용)
    // Rise(짧게) → 정점 유지(Holding: 이때 씬 활성화) → Release → 시간 기준 감소. unscaled
    // 씬 활성화로 프레임이 멈춰도 알파가 튀지 않게 두 가지 처리
    // 1) 정점 유지 중엔 시간 카운트 안 함(알파 1 고정)
    // 2) Release 직후 첫 프레임은 시간 진행 안 함. 호출부는 새 장면 렌더 후(WaitForEndOfFrame 이후)에 Release할 것,
    //    감소는 그다음 프레임부터 정상 프레임 시간으로 → 정지 직후 알파가 뚝 떨어지지 않음
    public sealed class ScreenFlash : MonoBehaviour {
        private const int SortingOrder = 2050;

        // 긴 프레임 대비 한 프레임 최대 진행 시간(초)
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

        // Release 전까지 유지. 감소 중이거나 끝났으면 false
        public bool AtPeak => _phase == Phase.Holding;

        public bool IsActive => _phase != Phase.Idle;

        public void Build(Color color) {
            _color = new Color(color.r, color.g, color.b, 1f); // 알파는 곡선이 결정
            var canvas = UiFactory.CreateCanvas("FlashCanvas", SortingOrder, transform);
            _root = canvas.gameObject;
            _image = new GameObject("Flash", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            _image.transform.SetParent(canvas.transform, false);
            _image.sprite = null;
            _image.color = new Color(_color.r, _color.g, _color.b, 0f);
            _image.raycastTarget = true; // 번쩍이는 동안 뒤 UI 클릭 차단
            UiFactory.Stretch(_image.rectTransform); // 레터박스 포함 캔버스 전체를 덮음
            _root.SetActive(false);
        }

        // 총 길이 기준으로 상승·하강 구간 분배 후 시작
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

        // 새 장면 렌더 후에 호출할 것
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

        // 연출 없이 즉시 제거(씬 정리·오류 경로)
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

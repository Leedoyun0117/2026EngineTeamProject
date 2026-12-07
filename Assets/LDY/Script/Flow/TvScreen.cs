using LDY.Flow.Core;
using UnityEngine;
using UnityEngine.UI;

namespace LDY.Flow {
    // 재시작 연출: 브라운관 TV 꺼짐/켜짐. 최상단 오버레이에 검은 막 4장(상하좌우) + 흰 줄 1장만 사용
    // 보이는 창(TvShape)이 세로로 눌려 가로 한 줄 → 중앙 점으로 모이며 꺼짐. 켜질 땐 역순
    // 좌표는 전부 정수 캔버스 px(정수 배율)라 도트 번짐 없음. unscaled라 timeScale 0에서도 진행
    public sealed class TvScreen : MonoBehaviour {
        private const int SortingOrder = 2000;

        // 씬 로드 직후 긴 프레임이 켜짐 연출을 통째로 삼키지 않게 한 프레임 최대 진행 시간(초)
        private const float MaxStep = 0.05f;

        private readonly TvOpenness _state = new TvOpenness();
        private RectTransform _bottom;
        private RectTransform _top;
        private RectTransform _left;
        private RectTransform _right;
        private RectTransform _line;
        private CanvasScaler _scaler;
        private GameObject _root;
        private float _offSeconds = 0.25f;
        private float _onSeconds = 0.25f;
        private float _holdSeconds = 0.05f;

        public float BlackHoldSeconds => _holdSeconds;

        // 완전히 꺼진 검은 화면
        public bool IsClosed => _state.IsClosed;

        // 완전히 켜짐 + 가리는 것 없음
        public bool IsOpen => _state.IsOpen;

        public void Build(FlowSettings settings) {
            _offSeconds = settings.tvOffSeconds;
            _onSeconds = settings.tvOnSeconds;
            _holdSeconds = settings.tvBlackHoldSeconds;

            var canvas = UiFactory.CreateCanvas("TvCanvas", SortingOrder, transform);
            _root = canvas.gameObject;
            _scaler = canvas.GetComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            _scaler.scaleFactor = 1f;

            // 꺼지는 동안 뒤 UI 클릭 차단용 레이캐스트 수신
            _bottom = NewBar("Bottom", canvas.transform, Color.black, true);
            _top = NewBar("Top", canvas.transform, Color.black, true);
            _left = NewBar("Left", canvas.transform, Color.black, true);
            _right = NewBar("Right", canvas.transform, Color.black, true);
            _line = NewBar("Line", canvas.transform, Color.white, false);
            _root.SetActive(false);
        }

        // 진행 중 연출에서 이어서 꺼짐. 완료 여부는 IsClosed로
        public void Close() {
            _state.Close();
            Activate();
        }

        // 대기 불필요 - 알아서 끝나고 스스로 꺼짐
        public void Open() {
            _state.Open();
            Activate();
        }

        // 번쩍임이 화면을 덮는 동안 깔아 두고, 새 장면 렌더 후 Open으로 켜는 용도
        public void SnapClose() {
            _state.SnapClosed();
            Activate();
        }

        // 일반 씬 전환 로딩 창을 가리지 않게
        public void SnapOpen() {
            _state.SnapOpen();
            if (_root != null) _root.SetActive(false);
        }

        private void Activate() {
            if (_root == null) return;
            _root.SetActive(true);
            Render();
        }

        private void Update() {
            if (_root == null || !_root.activeSelf) return;
            _state.Tick(Mathf.Min(Time.unscaledDeltaTime, MaxStep), _offSeconds, _onSeconds);
            Render();
            if (_state.IsOpen) _root.SetActive(false);
        }

        private void Render() {
            var factor = IntegerScale.Factor(Screen.width, Screen.height);
            _scaler.scaleFactor = factor;
            var width = Mathf.CeilToInt(Screen.width / (float)factor);
            var height = Mathf.CeilToInt(Screen.height / (float)factor);
            var window = TvShape.Compute(_state.Value, width, height);

            if (!window.Visible) {
                Place(_bottom, 0, 0, width, height);
                Place(_top, 0, 0, 0, 0);
                Place(_left, 0, 0, 0, 0);
                Place(_right, 0, 0, 0, 0);
                _line.gameObject.SetActive(false);
                return;
            }

            Place(_bottom, 0, 0, width, window.Bottom);
            Place(_top, 0, window.Top, width, height - window.Top);
            Place(_left, 0, window.Bottom, window.Left, window.Height);
            Place(_right, window.Right, window.Bottom, width - window.Right, window.Height);
            _line.gameObject.SetActive(window.Bright);
            if (window.Bright) Place(_line, window.Left, window.Bottom, window.Width, window.Height);
        }

        private static void Place(RectTransform rect, int x, int y, int width, int height) {
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(Mathf.Max(0, width), Mathf.Max(0, height));
        }

        private static RectTransform NewBar(string name, Transform parent, Color color, bool blocksRaycast) {
            var rect = UiFactory.Rect(name, parent);
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.pivot = Vector2.zero;
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = blocksRaycast;
            return rect;
        }
    }
}

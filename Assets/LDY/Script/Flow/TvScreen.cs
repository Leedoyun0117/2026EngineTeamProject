using LDY.Flow.Core;
using UnityEngine;
using UnityEngine.UI;

namespace LDY.Flow {
    // 재시작 연출: 옛날 브라운관 TV가 꺼졌다 켜진다. 맨 위 오버레이 캔버스에 검은 막 4장(위·아래·왼·오른)과 흰 줄 1장만 쓴다.
    // 보이는 창(TvShape)이 세로로 눌려 가로 한 줄이 되고, 그 줄이 가운데 점으로 모이며 꺼진다. 켜질 때는 거꾸로.
    // 모든 좌표는 정수 캔버스 픽셀(정수 배율)이라 픽셀 아트가 번지지 않는다. 시간은 unscaled라 timeScale 0에서도 흐른다.
    public sealed class TvScreen : MonoBehaviour {
        private const int SortingOrder = 2000;

        // 씬 로드 직후의 긴 프레임이 켜지는 연출을 통째로 삼키지 않게 한 프레임에 진행할 최대 시간(초)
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

        // 완전히 꺼져 검은 화면
        public bool IsClosed => _state.IsClosed;

        // 완전히 켜졌고 화면을 가리는 것이 없다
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

            // 꺼지는 동안 뒤의 UI가 눌리지 않게 막은 레이캐스트를 받는다
            _bottom = NewBar("Bottom", canvas.transform, Color.black, true);
            _top = NewBar("Top", canvas.transform, Color.black, true);
            _left = NewBar("Left", canvas.transform, Color.black, true);
            _right = NewBar("Right", canvas.transform, Color.black, true);
            _line = NewBar("Line", canvas.transform, Color.white, false);
            _root.SetActive(false);
        }

        // 화면을 끈다(진행 중이던 연출에서 이어서). 끝났는지는 IsClosed로 본다.
        public void Close() {
            _state.Close();
            Activate();
        }

        // 화면을 켠다. 기다릴 필요 없이 알아서 끝나고 스스로 꺼진다.
        public void Open() {
            _state.Open();
            Activate();
        }

        // 연출 없이 바로 꺼진(검은) 상태로. 번쩍임이 화면을 하얗게 덮은 동안 깔아 두고, 새 장면이 그려진 뒤 Open으로 켠다.
        public void SnapClose() {
            _state.SnapClosed();
            Activate();
        }

        // 연출 없이 바로 켠 상태로(일반 씬 전환의 로딩 창을 가리지 않게)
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

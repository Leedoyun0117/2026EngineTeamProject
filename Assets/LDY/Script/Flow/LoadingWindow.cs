using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LDY.Flow {
    // Win95 복사 진행 창 스타일 "실행 중..." 창. 씬 넘어가도 남도록 흐름 서비스 아래에 붙음
    public sealed class LoadingWindow : MonoBehaviour {
        private const float Width = 232f;
        private const float Height = 74f;
        private const float BarWidth = 208f;
        private const float SegmentStep = 9f;

        private readonly List<Image> _segments = new List<Image>();
        // 평소(일시정지 메뉴 900 위, TV 2000 아래) / 검은 TV 화면 위에 띄울 때
        private const int NormalOrder = 1000;
        private const int AboveTvOrder = 2010;

        private GameObject _root;
        private Canvas _canvas;
        private TextMeshProUGUI _caption;

        public void Build(UiSkin skin, bool slide = false) {
            var ui = new UiFactory(skin);
            var canvas = UiFactory.CreateCanvas("LoadingCanvas", NormalOrder, transform);
            _canvas = canvas;
            _root = canvas.gameObject;

            var blocker = ui.Solid("Blocker", canvas.transform, new Color(0f, 0f, 0f, 0.25f));
            blocker.raycastTarget = true;
            UiFactory.Stretch(blocker.rectTransform);

            var window = ui.Panel("Window", canvas.transform).rectTransform;
            window.anchorMin = window.anchorMax = window.pivot = new Vector2(0.5f, 0.5f);
            window.sizeDelta = new Vector2(Width, Height);
            // loadingSlide 켜졌을 때만 매번 위에서 내려옴. 컴포넌트가 없으면 위치를 움직이는 코드 자체가 없어서
            // 시작 위치가 남거나 다음에 어긋날 일이 없음(항상 중앙 고정)
            if (slide) window.gameObject.AddComponent<UiSlideIn>();

            // 로딩은 취소 불가라 닫기 버튼은 모양만(대화상자와 같은 자리)
            var title = ui.WindowTitleBar(window, "실행 중...", out _);
            ui.TitleButtonImage(title.transform, WindowChrome.TitleButton.Close);

            _caption = ui.NewText("Caption", window, "");
            UiFactory.Place(_caption.rectTransform, 10f, 22f, Width - 20f, 16f);

            var bar = ui.Sunken("Bar", window).rectTransform;
            UiFactory.Place(bar, 10f, 44f, BarWidth + 4f, 16f);
            var count = Mathf.FloorToInt(BarWidth / SegmentStep);
            for (var i = 0; i < count; i++) {
                var segment = ui.NewImage("Seg" + i, bar, skin.progressSegment, skin.selection);
                UiFactory.Place(segment.rectTransform, 3f + i * SegmentStep, 3f, SegmentStep - 2f, 10f);
                _segments.Add(segment);
            }

            Hide();
        }

        // 사망 재시작처럼 TV 꺼진 검은 화면 위에 보여야 할 때만. 끝나면 반드시 끌 것(SceneLoadRunner 담당)
        public void SetAboveTv(bool above) {
            if (_canvas != null) _canvas.sortingOrder = above ? AboveTvOrder : NormalOrder;
        }

        public bool IsVisible => _root != null && _root.activeSelf;

        // 진행 중이던 창을 이어받을 때 막대가 0으로 돌아가지 않게 시작 칸 지정. 기본 0은 기존 동작
        public void Show(string caption, float startProgress = 0f) {
            _caption.text = caption;
            SetProgress(startProgress);
            _root.SetActive(true);
        }

        public void SetProgress(float value) {
            var lit = Mathf.RoundToInt(Mathf.Clamp01(value) * _segments.Count);
            for (var i = 0; i < _segments.Count; i++) _segments[i].enabled = i < lit;
        }

        public void Hide() => _root.SetActive(false);
    }
}

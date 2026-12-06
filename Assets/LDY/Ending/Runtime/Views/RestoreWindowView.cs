using System.Collections.Generic;
using LDY.Flow;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LDY.Ending {
    // "Cursor.exe" 복원 창: 제목표시줄 + 문구 + 퍼센트 + 진행 막대. 생김새는 로딩 창(LoadingWindow)과 같은 Win95 스킨.
    internal sealed class RestoreWindowView {
        private const float Width = 232f;
        private const float Height = 74f;
        private const float BarWidth = 208f;
        private const float SegmentStep = 9f;

        private readonly RectTransform _window;
        private readonly List<Image> _segments = new List<Image>();
        private readonly TextMeshProUGUI _caption;
        private readonly TextMeshProUGUI _percent;
        private readonly string _restoring;
        private readonly string _restored;
        private int _lastLit = -1;
        private int _lastPercent = -1;

        public RestoreWindowView(UiFactory ui, Transform parent, EndingScript script, Vector2 center) {
            _restoring = script != null ? script.restoringCaption ?? "" : "";
            _restored = script != null && !string.IsNullOrEmpty(script.restoredCaption) ? script.restoredCaption : _restoring;

            _window = ui.Panel("RestoreWindow", parent).rectTransform;
            EndingUi.Center(_window, center.x, center.y, Width, Height);
            var title = ui.WindowTitleBar(_window, script != null ? script.windowTitle ?? "" : "", out _);
            ui.TitleButtonImage(title.transform, WindowChrome.TitleButton.Close);

            _caption = ui.NewText("Caption", _window, _restoring);
            UiFactory.Place(_caption.rectTransform, 10f, 22f, Width - 56f, 16f);
            _percent = ui.NewText("Percent", _window, "", null, TextAlignmentOptions.Right);
            UiFactory.Place(_percent.rectTransform, Width - 50f, 22f, 40f, 16f);

            var bar = ui.Sunken("Bar", _window).rectTransform;
            UiFactory.Place(bar, 10f, 44f, BarWidth + 4f, 16f);
            var count = Mathf.FloorToInt(BarWidth / SegmentStep);
            for (var i = 0; i < count; i++) {
                var segment = ui.NewImage("Seg" + i, bar, ui.Skin.progressSegment, ui.Skin.selection);
                UiFactory.Place(segment.rectTransform, 3f + i * SegmentStep, 3f, SegmentStep - 2f, 10f);
                segment.enabled = false;
                _segments.Add(segment);
            }

            EndingUi.SetActive(_window.gameObject, false);
        }

        // open: 세로 펼침(0이면 숨김), bar: 0~1
        public void Apply(float open, float bar, int percent) {
            var visible = open > 0f;
            EndingUi.SetActive(_window.gameObject, visible);
            if (!visible) return;
            _window.localScale = new Vector3(1f, open, 1f);

            var lit = Mathf.RoundToInt(Mathf.Clamp01(bar) * _segments.Count);
            if (lit != _lastLit) {
                _lastLit = lit;
                for (var i = 0; i < _segments.Count; i++) _segments[i].enabled = i < lit;
            }

            if (percent == _lastPercent) return;
            _lastPercent = percent;
            _percent.text = percent + "%";
            _caption.text = percent >= 100 ? _restored : _restoring;
        }
    }
}

using LDY.Flow;
using TMPro;
using UnityEngine;

namespace LDY.Ending {
    // 화면 아래쪽 글 한 줄. 타이핑은 maxVisibleCharacters로 드러내서 가운데 정렬이 글자마다 흔들리지 않는다.
    internal sealed class CaptionView {
        private const float Width = 600f;

        private readonly TextMeshProUGUI _label;
        private readonly Color _color;
        private string _current;

        public CaptionView(UiFactory ui, Transform parent, EndingSettings settings, Vector2 center) {
            _color = settings.lineColor;
            _label = ui.NewText("Line", parent, "", _color, TextAlignmentOptions.Center);
            if (settings.lineFont != null) _label.font = settings.lineFont;
            _label.fontSize = settings.lineFontSize;
            _label.overflowMode = TextOverflowModes.Overflow;
            EndingUi.Center(_label.rectTransform, center.x, center.y, Width, settings.lineFontSize * 2f);
            _label.enabled = false;
        }

        public void Show(string text, int visible, float alpha) {
            var shown = alpha > 0f && !string.IsNullOrEmpty(text);
            EndingUi.SetVisible(_label, shown);
            if (!shown) return;
            if (_current != text) {
                _current = text;
                _label.text = text;
            }

            if (_label.maxVisibleCharacters != visible) _label.maxVisibleCharacters = visible;
            var c = _color;
            c.a *= alpha;
            _label.color = c;
        }
    }
}

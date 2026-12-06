using LDY.Flow;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LDY.Ending {
    // 오른쪽 아래 "길게 눌러 건너뛰기" 안내와 누르는 동안 차오르는 가는 막대.
    internal sealed class SkipHintView {
        private const float GaugeWidth = 64f;
        private static readonly Color HintColor = new Color(1f, 1f, 1f, 0.55f);
        private static readonly Color GaugeBackColor = new Color(1f, 1f, 1f, 0.15f);

        private readonly RectTransform _root;
        private readonly RectTransform _fill;

        public SkipHintView(UiFactory ui, Transform parent, string hint) {
            _root = UiFactory.Rect("SkipHint", parent);
            _root.anchorMin = _root.anchorMax = _root.pivot = new Vector2(1f, 0f);
            _root.anchoredPosition = new Vector2(-8f, 6f);
            _root.sizeDelta = new Vector2(200f, 20f);

            var label = ui.NewText("Hint", _root, hint ?? "", HintColor, TextAlignmentOptions.Right);
            UiFactory.Place(label.rectTransform, 0f, 0f, 200f, 14f);

            var back = ui.Solid("GaugeBack", _root, GaugeBackColor);
            UiFactory.Place(back.rectTransform, 200f - GaugeWidth, 16f, GaugeWidth, 2f);
            var fill = ui.Solid("Gauge", back.transform, Color.white);
            _fill = fill.rectTransform;
            _fill.anchorMin = Vector2.zero;
            _fill.anchorMax = new Vector2(0f, 1f);
            _fill.pivot = new Vector2(0f, 0.5f);
            _fill.offsetMin = Vector2.zero;
            _fill.offsetMax = Vector2.zero;
        }

        public void Apply(bool visible, float progress) {
            CreditsUi.SetActive(_root.gameObject, visible);
            if (!visible) return;
            _fill.sizeDelta = new Vector2(Mathf.Round(GaugeWidth * Mathf.Clamp01(progress)), 0f);
        }
    }
}

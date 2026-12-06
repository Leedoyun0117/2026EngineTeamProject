using System.Collections.Generic;
using LDY.Ending.Core;
using LDY.Flow;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LDY.Ending {
    // Win95 창(제목표시줄 + 안쪽 흰 칸) 안에서 크레딧 줄들이 아래 → 위로 흐른다. 창 밖으로 나간 줄은 RectMask2D가 자른다.
    // 줄 높이는 TMP로 실제 글꼴·폭 기준(줄바꿈 포함)으로 재고, 위치·스크롤 거리 계산은 Core(CreditsLayout)가 한다.
    internal sealed class CreditsWindowView {
        public const float Width = 480f;
        public const float Height = 300f;
        private const float FieldTop = 22f;
        private const float FieldMargin = 6f;
        private const float ViewportInset = 4f;
        private const float TextSidePadding = 8f;

        private readonly RectTransform _window;
        private readonly RectTransform _content;

        public CreditsWindowView(UiFactory ui, Transform parent, EndingSettings settings, IReadOnlyList<CreditLine> lines) {
            var script = settings.script;
            _window = ui.Panel("CreditsWindow", parent).rectTransform;
            CreditsUi.Center(_window, 0f, 0f, Width, Height);
            var title = ui.WindowTitleBar(_window, script != null ? script.windowTitle ?? "" : "", out _);
            ui.TitleButtonImage(title.transform, WindowChrome.TitleButton.Close);

            var field = ui.Sunken("Field", _window).rectTransform;
            UiFactory.Place(field, FieldMargin, FieldTop, Width - FieldMargin * 2f, Height - FieldTop - FieldMargin);
            var viewport = UiFactory.Rect("Viewport", field);
            UiFactory.Stretch(viewport, ViewportInset, ViewportInset, ViewportInset, ViewportInset);
            viewport.gameObject.AddComponent<RectMask2D>();
            var viewportHeight = Height - FieldTop - FieldMargin - ViewportInset * 2f;
            var textWidth = Width - FieldMargin * 2f - ViewportInset * 2f - TextSidePadding * 2f;

            // 내용: 보기 영역 바닥에 붙여 두고 위쪽 끝(pivot)을 스크롤 값만큼 올린다.
            _content = UiFactory.Rect("Content", viewport);
            _content.anchorMin = new Vector2(0f, 0f);
            _content.anchorMax = new Vector2(1f, 0f);
            _content.pivot = new Vector2(0.5f, 1f);
            _content.offsetMin = new Vector2(TextSidePadding, 0f);
            _content.offsetMax = new Vector2(-TextSidePadding, 0f);

            var labels = new List<TextMeshProUGUI>(lines.Count);
            var heights = new List<float>(lines.Count);
            foreach (var line in lines) {
                var label = NewLine(ui, settings, line);
                labels.Add(label);
                heights.Add(Mathf.Ceil(label.GetPreferredValues(line.Text, textWidth, 0f).y));
            }

            Layout = new CreditsLayout(lines, heights, viewportHeight);
            for (var i = 0; i < Layout.Count; i++) {
                var rect = labels[i].rectTransform;
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(1f, 1f);
                rect.pivot = new Vector2(0.5f, 1f);
                rect.anchoredPosition = new Vector2(0f, -Layout.TopOf(i));
                rect.sizeDelta = new Vector2(0f, heights[i]);
            }

            _content.sizeDelta = new Vector2(_content.sizeDelta.x, Layout.ContentHeight);
            Apply(false, 0f);
        }

        public CreditsLayout Layout { get; }

        public void Apply(bool visible, float scroll) {
            CreditsUi.SetActive(_window.gameObject, visible);
            if (!visible) return;
            _content.anchoredPosition = new Vector2(0f, Mathf.Round(scroll));
        }

        // 제목·마지막 줄은 큰 글꼴, 역할은 강조색, 이름은 본문. 줄이 폭보다 길면(URL 등) 줄바꿈해서 잘리지 않게 한다.
        private TextMeshProUGUI NewLine(UiFactory ui, EndingSettings settings, CreditLine line) {
            var skin = ui.Skin;
            var color = line.Kind == CreditLineKind.Role ? skin.selection : skin.text;
            var label = ui.NewText(line.Kind.ToString(), _content, line.Text, color, TextAlignmentOptions.Top);
            label.textWrappingMode = TextWrappingModes.Normal;
            label.overflowMode = TextOverflowModes.Overflow;
            if (line.Kind == CreditLineKind.Title || line.Kind == CreditLineKind.Thanks) {
                if (settings.titleFont != null) label.font = settings.titleFont;
                label.fontSize = line.Kind == CreditLineKind.Title ? settings.titleFontSize : settings.thanksFontSize;
            }

            return label;
        }
    }
}

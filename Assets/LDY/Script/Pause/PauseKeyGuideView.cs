using System;
using System.Collections.Generic;
using LDY.Flow;
using LDY.Pause.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LDY.Script {
    // 키 가이드 창: 탭 + 키보드/마우스 그림(임시 사각형) + 키별 설명 목록 + 뒤로 가기.
    // 내용은 모두 KeyGuideModel(KeyGuideTable)에서 온다. 여기에는 키 이름이 없다.
    internal sealed class PauseKeyGuideView {
        private const float Width = 380f;
        private const float Height = 246f;
        private const float TabWidth = 56f;
        private const float TabHeight = 13f;
        private const float TabTop = 2f;
        private const float TabY = 21f;
        private const float BodyY = TabY + TabTop + TabHeight;
        private const float KeyUnit = 16f;
        private const float PictureX = 16f;
        private const float PictureY = 44f;
        private const float ListY = 132f;
        private const float RowHeight = 14f;
        private const float BackWidth = 72f;
        private const float BackHeight = 18f;
        private const string Title = "키 가이드";
        private const string BackCaption = "뒤로 가기";
        private const string Hint = "좌/우 탭   위/아래 선택   Enter 확인   ESC 뒤로";

        private static readonly Color Border = new Color32(0x20, 0x20, 0x20, 0xFF);

        private readonly Dictionary<string, (Image fill, TextMeshProUGUI caption)> _cells =
            new Dictionary<string, (Image, TextMeshProUGUI)>();

        private readonly List<Image> _tabs = new List<Image>();
        private readonly List<Image> _rowBacks = new List<Image>();
        private readonly List<TextMeshProUGUI> _rowLabels = new List<TextMeshProUGUI>();
        private readonly List<TextMeshProUGUI> _rowTexts = new List<TextMeshProUGUI>();
        private UiSkin _skin;
        private Image _mouseFill;
        private Image _backMark;
        private TextMeshProUGUI _backCaption;

        public GameObject Root { get; private set; }
        public event Action<KeyTab> TabClicked;
        public event Action<int> RowClicked;
        public event Action BackClicked;

        public void Build(UiFactory ui, Transform canvas, int maxRows) {
            _skin = ui.Skin;
            var window = ui.Panel("KeyGuideWindow", canvas).rectTransform;
            window.anchorMin = window.anchorMax = window.pivot = new Vector2(0.5f, 0.5f);
            window.sizeDelta = new Vector2(Width, Height);
            Root = window.gameObject;
            Root.AddComponent<UiSlideIn>();

            var bar = ui.WindowTitleBar(window, Title, out _);
            ui.TitleButton(bar.transform, WindowChrome.TitleButton.Close).onClick.AddListener(() => BackClicked?.Invoke());

            BuildTabs(ui, window);
            UiFactory.Place(ui.Sunken("Body", window).rectTransform, 6f, BodyY, Width - 12f, 166f);
            BuildKeyboard(ui, window);
            BuildMouse(ui, window);
            BuildLegend(ui, window);
            BuildRows(ui, window, maxRows);

            var hint = ui.NewText("Hint", window, Hint, _skin.disabled, TextAlignmentOptions.Center);
            UiFactory.Place(hint.rectTransform, 10f, 206f, Width - 20f, 12f);

            var x = (Width - BackWidth) * 0.5f;
            _backMark = ui.Solid("Mark_Back", window, Color.clear);
            UiFactory.Place(_backMark.rectTransform, x - 2f, 220f, BackWidth + 4f, BackHeight + 4f);
            var back = ui.NewButton("Back", window, BackCaption);
            UiFactory.Place((RectTransform)back.transform, x, 222f, BackWidth, BackHeight);
            _backCaption = back.GetComponentInChildren<TextMeshProUGUI>();
            back.onClick.AddListener(() => BackClicked?.Invoke());
            Root.SetActive(false);
        }

        public void Show(KeyGuideModel model) {
            for (var i = 0; i < _tabs.Count; i++) {
                var on = i == (int)model.Tab;
                _tabs[i].sprite = on ? _skin.tabActive : _skin.tab;
                var rect = _tabs[i].rectTransform;
                rect.sizeDelta = new Vector2(TabWidth, on ? TabHeight + TabTop : TabHeight);
                rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -(on ? TabY : TabY + TabTop));
            }

            var used = model.TabKeys();
            foreach (var pair in _cells) {
                var selected = model.IsSelectedKey(pair.Key);
                var inTab = used.Contains(pair.Key);
                pair.Value.fill.color = selected ? _skin.selection : inTab ? _skin.paper : _skin.face;
                pair.Value.caption.color = selected ? _skin.selectionText : inTab ? _skin.text : _skin.disabled;
            }

            _mouseFill.color = model.MouseLit ? _skin.selection : model.TabUsesMouse() ? _skin.paper : _skin.face;

            for (var i = 0; i < _rowBacks.Count; i++) {
                var visible = i < model.Rows.Count;
                _rowBacks[i].gameObject.SetActive(visible);
                if (!visible) continue;
                var on = model.Focus == i;
                _rowBacks[i].color = on ? _skin.selection : Color.clear;
                _rowLabels[i].text = model.Rows[i].Label;
                _rowTexts[i].text = model.Rows[i].Description;
                _rowLabels[i].color = _rowTexts[i].color = on ? _skin.selectionText : _skin.text;
            }

            var backOn = model.BackFocused;
            _backMark.color = backOn ? _skin.selection : Color.clear;
            _backCaption.color = backOn ? _skin.selectionText : _skin.text;
        }

        private void BuildTabs(UiFactory ui, RectTransform window) {
            for (var i = 0; i < KeyGuideTable.TabNames.Count; i++) {
                var tab = (KeyTab)i;
                var image = ui.NewImage("Tab_" + tab, window, _skin.tab);
                UiFactory.Place(image.rectTransform, 8f + i * (TabWidth - 2f), TabY + TabTop, TabWidth, TabHeight);
                image.raycastTarget = true;
                UiFactory.Stretch(ui.NewText("Caption", image.transform, KeyGuideTable.TabNames[i], null,
                    TextAlignmentOptions.Center).rectTransform);
                var button = image.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                button.onClick.AddListener(() => TabClicked?.Invoke(tab));
                _tabs.Add(image);
            }
        }

        private void BuildKeyboard(UiFactory ui, RectTransform window) {
            foreach (var cell in KeyGuideFilter.VisibleCells(KeyPicture.Cells, KeyGuideTable.ShowDeveloperKeys)) {
                var x = PictureX + cell.X * KeyUnit;
                var y = PictureY + cell.Y * KeyUnit;
                var width = cell.Width * KeyUnit - 2f;
                var border = ui.Solid("Key_" + cell.Id, window, Border);
                UiFactory.Place(border.rectTransform, x, y, width, 14f);
                var fill = ui.Solid("Fill", border.transform, _skin.face);
                UiFactory.Stretch(fill.rectTransform, 1f, 1f, 1f, 1f);
                var caption = ui.NewText("Caption", fill.transform, cell.Caption, null, TextAlignmentOptions.Center);
                UiFactory.Stretch(caption.rectTransform);
                _cells[cell.Id] = (fill, caption);
            }
        }

        // 마우스 그림도 임시 사각형: 몸통 + 가운데 줄
        private void BuildMouse(UiFactory ui, RectTransform window) {
            const float x = 176f;
            const float y = 46f;
            var border = ui.Solid("Mouse", window, Border);
            UiFactory.Place(border.rectTransform, x, y, 22f, 34f);
            _mouseFill = ui.Solid("Fill", border.transform, _skin.face);
            UiFactory.Stretch(_mouseFill.rectTransform, 1f, 1f, 1f, 1f);
            UiFactory.Place(ui.Solid("Split", border.transform, Border).rectTransform, 10f, 1f, 2f, 13f);
            UiFactory.Place(ui.Solid("Divider", border.transform, Border).rectTransform, 1f, 14f, 20f, 1f);
            var caption = ui.NewText("MouseCaption", window, "마우스", _skin.text, TextAlignmentOptions.Center);
            UiFactory.Place(caption.rectTransform, x - 11f, y + 38f, 44f, 12f);
        }

        private void BuildLegend(UiFactory ui, RectTransform window) {
            var entries = new[] {
                (_skin.selection, "선택한 줄의 키"),
                (_skin.paper, "이 탭에서 쓰는 키"),
                (_skin.face, "다른 탭의 키")
            };
            for (var i = 0; i < entries.Length; i++) {
                var y = 52f + i * 16f;
                var border = ui.Solid("LegendBorder" + i, window, Border);
                UiFactory.Place(border.rectTransform, 236f, y, 12f, 12f);
                UiFactory.Stretch(ui.Solid("Fill", border.transform, entries[i].Item1).rectTransform, 1f, 1f, 1f, 1f);
                UiFactory.Place(ui.NewText("LegendText" + i, window, entries[i].Item2).rectTransform, 254f, y - 1f, 118f,
                    14f);
            }
        }

        private void BuildRows(UiFactory ui, RectTransform window, int maxRows) {
            for (var i = 0; i < maxRows; i++) {
                var index = i;
                var back = ui.Solid("Row" + i, window, Color.clear);
                back.raycastTarget = true;
                UiFactory.Place(back.rectTransform, 14f, ListY + i * RowHeight, Width - 28f, RowHeight);
                var button = back.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                button.onClick.AddListener(() => RowClicked?.Invoke(index));
                var label = ui.NewText("Key", back.transform, "");
                UiFactory.Place(label.rectTransform, 6f, 0f, 56f, RowHeight);
                var text = ui.NewText("Description", back.transform, "");
                UiFactory.Place(text.rectTransform, 66f, 0f, Width - 28f - 72f, RowHeight);
                _rowBacks.Add(back);
                _rowLabels.Add(label);
                _rowTexts.Add(text);
            }
        }
    }
}

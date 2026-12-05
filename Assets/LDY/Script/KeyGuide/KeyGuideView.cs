using System;
using System.Collections.Generic;
using LDY.Flow;
using LDY.KeyGuide.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LDY.KeyGuide {
    // 키 가이드 창 그리기만 맡는다: 제목표시줄, 슬라이드(제목·그림 칸·설명·키 상자), 좌우 화살표, 장 표시, 안내, 닫기 버튼.
    // 문구는 모두 KeyGuideData에서, 그림·기호는 KeyGuideSkin에서 온다. 상태 판단은 KeyGuidePager/KeyGuideArrowRule.
    internal sealed class KeyGuideView {
        private const float Width = 360f;
        private const float Height = 226f;
        private const float BodyX = 30f;
        private const float BodyY = 22f;
        private const float BodyWidth = Width - BodyX * 2f;
        private const float BodyHeight = 150f;
        private const float Inner = 10f;
        private const float PictureHeight = 56f;
        private const float KeyHeight = 16f;
        private const float KeyGap = 4f;
        private const float KeyCharWidth = 6f;
        private const float CloseWidth = 84f;
        private const float CloseHeight = 18f;

        private static readonly Color Border = new Color32(0x20, 0x20, 0x20, 0xFF);

        private readonly List<(Image border, TextMeshProUGUI label)> _keys = new List<(Image, TextMeshProUGUI)>();
        private UiFactory _factory;
        private UiSkin _ui;
        private KeyGuideSkin _skin;
        private TextMeshProUGUI _windowTitle;
        private GameObject _titleClose;
        private TextMeshProUGUI _slideTitle;
        private Image _picture;
        private TextMeshProUGUI _description;
        private RectTransform _keyRow;
        private TextMeshProUGUI _dots;
        private TextMeshProUGUI _hint;
        private Button _close;
        private TextMeshProUGUI _closeCaption;
        private Image _closeMark;

        public GameObject Root { get; private set; }
        public KeyGuideArrowView Previous { get; private set; }
        public KeyGuideArrowView Next { get; private set; }
        public event Action CloseClicked;
        public event Action CancelClicked;

        public void Build(UiFactory ui, KeyGuideSkin skin, Transform canvas) {
            _factory = ui;
            _ui = ui.Skin;
            _skin = skin;

            // 화면 전체를 덮어 뒤쪽 UI 클릭을 막는다
            var blocker = ui.Solid("Blocker", canvas, new Color(0f, 0f, 0f, 0.45f));
            blocker.raycastTarget = true;
            UiFactory.Stretch(blocker.rectTransform);
            Root = blocker.gameObject;

            var window = ui.Panel("KeyGuideWindow", blocker.transform).rectTransform;
            window.anchorMin = window.anchorMax = window.pivot = new Vector2(0.5f, 0.5f);
            window.sizeDelta = new Vector2(Width, Height);
            window.gameObject.AddComponent<UiSlideIn>();

            var bar = ui.WindowTitleBar(window, "", out _windowTitle);
            var x = ui.TitleButton(bar.transform, WindowChrome.TitleButton.Close);
            x.onClick.AddListener(() => {
                ClearSelection();
                CancelClicked?.Invoke();
            });
            _titleClose = x.gameObject;

            UiFactory.Place(ui.Sunken("Body", window).rectTransform, BodyX, BodyY, BodyWidth, BodyHeight);
            BuildSlide(ui, window);

            // 화살표: 창 좌우 가장자리, 본문 세로 가운데
            var arrowY = BodyY + (BodyHeight - KeyGuideArrowView.Size) * 0.5f;
            Previous = KeyGuideArrowView.Create(ui, window, skin, true);
            UiFactory.Place((RectTransform)Previous.transform, (BodyX - KeyGuideArrowView.Size) * 0.5f, arrowY,
                KeyGuideArrowView.Size, KeyGuideArrowView.Size);
            Next = KeyGuideArrowView.Create(ui, window, skin, false);
            UiFactory.Place((RectTransform)Next.transform, Width - (BodyX + KeyGuideArrowView.Size) * 0.5f, arrowY,
                KeyGuideArrowView.Size, KeyGuideArrowView.Size);

            _dots = ui.NewText("Dots", window, "", _ui.text, TextAlignmentOptions.Center);
            UiFactory.Place(_dots.rectTransform, BodyX, BodyY + BodyHeight + 3f, BodyWidth, 12f);

            var closeY = Height - 8f - CloseHeight;
            _hint = ui.NewText("Hint", window, "", _ui.disabled);
            UiFactory.Place(_hint.rectTransform, 10f, closeY + 2f, Width - CloseWidth - 30f, 14f);

            var closeX = Width - 10f - CloseWidth;
            _closeMark = ui.Solid("Mark_Close", window, Color.clear);
            UiFactory.Place(_closeMark.rectTransform, closeX - 2f, closeY - 2f, CloseWidth + 4f, CloseHeight + 4f);
            _close = ui.NewButton("Close", window, "");
            UiFactory.Place((RectTransform)_close.transform, closeX, closeY, CloseWidth, CloseHeight);
            _closeCaption = _close.GetComponentInChildren<TextMeshProUGUI>();
            if (_closeCaption == null) {
                _closeCaption = ui.NewText("Caption", _close.transform, "", null, TextAlignmentOptions.Center);
                UiFactory.Stretch(_closeCaption.rectTransform, 2f, 0f, 2f, 0f);
            }

            _close.onClick.AddListener(() => {
                ClearSelection(); // 클릭으로 선택된 버튼이 Enter/Space 제출을 또 받지 않게
                CloseClicked?.Invoke();
            });

            Root.SetActive(false);
        }

        private void BuildSlide(UiFactory ui, RectTransform window) {
            var left = BodyX + Inner;
            var width = BodyWidth - Inner * 2f;
            _slideTitle = ui.NewText("SlideTitle", window, "", _ui.selection);
            UiFactory.Place(_slideTitle.rectTransform, left, BodyY + 6f, width, 14f);

            _picture = ui.NewImage("Picture", window, null, Color.clear);
            _picture.preserveAspect = true;
            UiFactory.Place(_picture.rectTransform, left, BodyY + 24f, width, PictureHeight);

            _description = ui.NewText("Description", window, "");
            _description.textWrappingMode = TextWrappingModes.Normal;
            _description.overflowMode = TextOverflowModes.Truncate;
            _description.alignment = TextAlignmentOptions.TopLeft;

            _keyRow = UiFactory.Rect("Keys", window);
            UiFactory.Place(_keyRow, left, BodyY + BodyHeight - 8f - KeyHeight, width, KeyHeight);
        }

        public void Show(KeyGuideData data, KeyGuidePager pager) {
            _windowTitle.text = data.windowTitle;
            _titleClose.SetActive(pager.CanCancel);

            var slide = pager.Count > 0 ? data.slides[pager.Index] : null;
            _slideTitle.text = slide != null ? slide.title : "";
            var hasPicture = slide != null && slide.picture != null;
            _picture.gameObject.SetActive(hasPicture);
            if (hasPicture) {
                _picture.sprite = slide.picture;
                _picture.color = Color.white;
            }

            // 그림이 있으면 설명은 그림 아래로 내려가 높이가 줄어든다
            var left = BodyX + Inner;
            var width = BodyWidth - Inner * 2f;
            var top = BodyY + 24f + (hasPicture ? PictureHeight + 4f : 0f);
            var bottom = BodyY + BodyHeight - 8f - KeyHeight - 4f;
            UiFactory.Place(_description.rectTransform, left, top, width, Mathf.Max(12f, bottom - top));
            _description.text = slide != null ? slide.description : "";
            ShowKeys(slide != null ? slide.keyLabels : null);

            _dots.text = KeyGuideDots.Build(pager.Count, pager.Index, _skin.dotOn, _skin.dotOff);

            _hint.text = pager.CanCancel ? data.reviewHint : pager.IsLast ? data.firstRunEndHint : data.firstRunHint;

            var canClose = pager.CanClose;
            var highlighted = KeyGuideArrowRule.CloseHighlighted(pager);
            _closeCaption.text = data.closeCaption;
            _close.interactable = canClose;
            _close.GetComponent<Image>().color = canClose ? Color.white : new Color(1f, 1f, 1f, 0.6f);
            _closeCaption.color = canClose ? _ui.text : _ui.disabled;
            _closeMark.color = highlighted ? _ui.selection : Color.clear;
        }

        // 키 상자는 가운데 정렬로 늘어놓는다. 모자라면 만들고 남으면 숨긴다.
        private void ShowKeys(IReadOnlyList<string> labels) {
            var count = labels != null ? labels.Count : 0;
            while (_keys.Count < count) _keys.Add(NewKey());

            var widths = new float[count];
            var total = 0f;
            for (var i = 0; i < count; i++) {
                widths[i] = Mathf.Max(KeyHeight, (labels[i] ?? "").Length * KeyCharWidth + 8f);
                total += widths[i] + (i > 0 ? KeyGap : 0f);
            }

            var x = (_keyRow.rect.width > 0f ? _keyRow.rect.width : BodyWidth - Inner * 2f) * 0.5f - total * 0.5f;
            for (var i = 0; i < _keys.Count; i++) {
                var visible = i < count;
                _keys[i].border.gameObject.SetActive(visible);
                if (!visible) continue;
                _keys[i].label.text = labels[i];
                UiFactory.Place(_keys[i].border.rectTransform, Mathf.Round(x), 0f, widths[i], KeyHeight);
                x += widths[i] + KeyGap;
            }
        }

        private (Image, TextMeshProUGUI) NewKey() {
            var border = _factory.Solid("Key", _keyRow, Border);
            var fill = _factory.Solid("Fill", border.transform, _ui.paper);
            UiFactory.Stretch(fill.rectTransform, 1f, 1f, 1f, 2f); // 아래를 두껍게: 키캡 느낌
            var label = _factory.NewText("Label", fill.transform, "", _ui.text, TextAlignmentOptions.Center);
            UiFactory.Stretch(label.rectTransform);
            return (border, label);
        }

        public static void ClearSelection() {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }
    }
}

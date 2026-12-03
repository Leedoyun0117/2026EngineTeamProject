using System;
using LDY.Flow;
using LDY.Pause.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LDY.Script {
    // 일시정지 메뉴 첫 화면: 항목 5개. 키보드 선택 표시와 마우스 클릭을 같이 받는다.
    internal sealed class PauseMainView {
        private const float Width = 232f;
        private const float RowHeight = 18f;
        private const float ListTop = 24f;
        private const string Title = "일시정지";
        private const string Hint = "위/아래 선택   Enter 실행   ESC 닫기";

        // PauseItem 순서와 같다
        private static readonly string[] Labels = { "계속하기", "설정", "키 가이드", "다시 시작", "스테이지 선택" };

        private readonly Image[] _backs = new Image[Labels.Length];
        private readonly TextMeshProUGUI[] _labels = new TextMeshProUGUI[Labels.Length];
        private UiSkin _skin;

        public GameObject Root { get; private set; }
        public event Action<PauseItem> Clicked;

        public void Build(UiFactory ui, Transform canvas) {
            _skin = ui.Skin;
            var listHeight = RowHeight * Labels.Length + 8f;
            var height = ListTop + listHeight + 26f;

            var window = ui.Panel("MainWindow", canvas).rectTransform;
            window.anchorMin = window.anchorMax = window.pivot = new Vector2(0.5f, 0.5f);
            window.sizeDelta = new Vector2(Width, height);
            Root = window.gameObject;
            Root.AddComponent<UiSlideIn>();

            var bar = ui.WindowTitleBar(window, Title, out _);
            ui.TitleButton(bar.transform, WindowChrome.TitleButton.Close).onClick
                .AddListener(() => Clicked?.Invoke(PauseItem.Resume));

            var list = ui.Sunken("List", window).rectTransform;
            UiFactory.Place(list, 8f, ListTop, Width - 16f, listHeight);
            for (var i = 0; i < Labels.Length; i++) {
                var item = (PauseItem)i;
                var back = ui.Solid("Row" + i, list, Color.clear);
                back.raycastTarget = true;
                UiFactory.Place(back.rectTransform, 4f, 4f + i * RowHeight, Width - 24f, RowHeight);
                var button = back.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                button.onClick.AddListener(() => Clicked?.Invoke(item));
                var label = ui.NewText("Label", back.transform, Labels[i]);
                UiFactory.Stretch(label.rectTransform, 6f, 0f, 6f, 0f);
                _backs[i] = back;
                _labels[i] = label;
            }

            var hint = ui.NewText("Hint", window, Hint, _skin.disabled);
            UiFactory.Place(hint.rectTransform, 10f, height - 20f, Width - 20f, 14f);
            Root.SetActive(false);
        }

        public void Show(PauseItem selected) {
            for (var i = 0; i < _backs.Length; i++) {
                var on = i == (int)selected;
                _backs[i].color = on ? _skin.selection : Color.clear;
                _labels[i].color = on ? _skin.selectionText : _skin.text;
            }
        }
    }
}

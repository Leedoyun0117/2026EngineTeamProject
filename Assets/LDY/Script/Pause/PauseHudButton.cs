using System;
using LDY.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace LDY.Script {
    // 오른쪽 위 톱니 버튼. HUD.prefab과 별도로 런타임 생성
    // 위치 근거: 위 중앙은 토스트(y-6)·능력 획득 배너(y-24), 아래는 작업표시줄·생각.txt, 말풍선은 대상 위라
    // 모서리가 제일 한가함. 왼쪽 위는 후속 HUD용으로 비워 둠
    internal sealed class PauseHudButton {
        public const float Size = 16f;
        public const float Margin = 4f;

        // 임시 그림(11x11). 아트 나오면 sprite만 교체
        private static readonly string[] Gear = {
            "....XXX....",
            ".XX.XXX.XX.",
            ".XXXXXXXXX.",
            "..XXXXXXX..",
            "XXXXX.XXXXX",
            "XXXX...XXXX",
            "XXXXX.XXXXX",
            "..XXXXXXX..",
            ".XXXXXXXXX.",
            ".XX.XXX.XX.",
            "....XXX...."
        };

        private Sprite _gear;

        public GameObject Root { get; private set; }

        public void Build(UiFactory ui, Transform canvas, Action onClick) {
            var button = ui.NewButton("MenuButton", canvas, "");
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(-Margin, -Margin);
            rect.sizeDelta = new Vector2(Size, Size);
            button.onClick.AddListener(() => onClick());

            _gear = MakeGear();
            var icon = ui.NewImage("Gear", button.transform, _gear);
            icon.color = ui.Skin.text;
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = icon.rectTransform.pivot =
                new Vector2(0.5f, 0.5f);
            icon.rectTransform.anchoredPosition = Vector2.zero;
            icon.rectTransform.sizeDelta = new Vector2(11f, 11f);
            Root = button.gameObject;
            Root.SetActive(false);
        }

        private static Sprite MakeGear() {
            var size = Gear.Length;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "PauseGear"
            };
            for (var row = 0; row < size; row++)
            for (var column = 0; column < size; column++)
                texture.SetPixel(column, size - 1 - row, Gear[row][column] == 'X' ? Color.white : Color.clear);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 1f);
        }
    }
}

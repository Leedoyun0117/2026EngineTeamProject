using System;
using LDY.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace LDY.Script {
    // 화면 오른쪽 위 구석의 작은 메뉴 버튼(톱니). HUD.prefab과 따로 런타임에 만든다.
    // 위치 근거: 위쪽 가운데는 토스트(y-6)와 능력 획득 배너(y-24), 아래는 작업표시줄과 생각.txt 창, 월드 말풍선은 대상 위라
    // 화면 모서리가 가장 한가하다. 왼쪽 위는 후속 HUD가 쓰기 쉬워 남겨 두고 오른쪽 위를 쓴다.
    internal sealed class PauseHudButton {
        public const float Size = 16f;
        public const float Margin = 4f;

        // 임시 그림(11x11). 별도 아트가 생기면 sprite를 바꿔 끼우면 된다.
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

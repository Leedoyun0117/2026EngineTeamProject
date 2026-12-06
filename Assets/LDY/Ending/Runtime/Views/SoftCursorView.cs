using LDY.Flow;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LDY.Ending {
    // 마지막 비트의 "캐릭터가 된 포인터". OS 포인터는 EndingGameLock이 숨기고, 이 그림이 마우스 위치를 따라다닌다.
    // 선택 화면에는 재사용할 캐릭터 포인터 컴포넌트가 없어(포인터 정책은 OS 포인터 표시/숨김만 한다) 간단한 소프트웨어 커서로 그린다.
    // 그림의 왼쪽 위가 포인터 끝(핫스팟)이다.
    internal sealed class SoftCursorView {
        private readonly RectTransform _canvas;
        private readonly Image _image;

        public SoftCursorView(UiFactory ui, RectTransform canvas, Sprite sprite, float size) {
            _canvas = canvas;
            _image = ui.NewImage("Pointer", canvas, sprite, Color.white);
            _image.type = Image.Type.Simple;
            _image.preserveAspect = true;
            var rect = _image.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = EndingUi.Fit(sprite, size);
            rect.anchoredPosition = Vector2.zero;
            _image.enabled = false;
        }

        public void Apply(float alpha) {
            EndingUi.SetVisible(_image, alpha > 0f);
            if (alpha <= 0f) return;
            EndingUi.SetAlpha(_image, alpha);
            var mouse = Mouse.current;
            if (mouse == null) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvas, mouse.position.ReadValue(), null,
                    out var local)) return;
            _image.rectTransform.anchoredPosition = new Vector2(Mathf.Round(local.x), Mathf.Round(local.y));
        }
    }
}

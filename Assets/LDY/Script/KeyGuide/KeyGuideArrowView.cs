using System;
using LDY.Flow;
using LDY.KeyGuide.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LDY.KeyGuide {
    // ◀ / ▶ 화살표 하나. 좌우가 같은 컴포넌트를 쓰고 방향만 다르다.
    // 상태 3종(기본/눌림/비활성). Button(Selectable)을 쓰지 않고 포인터 이벤트만 받아서 EventSystem 선택(키보드 포커스)을 가져가지 않는다.
    // KeyGuideSkin에 화살표 그림이 있으면 그림, 없으면 버튼 바탕 + 기호 글자.
    public sealed class KeyGuideArrowView : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler,
        IPointerClickHandler {
        public const float Size = 18f;

        private UiSkin _ui;
        private KeyGuideSkin _skin;
        private Image _face;
        private TextMeshProUGUI _glyph;
        private CanvasGroup _group;
        private bool _previous;
        private bool _enabled = true;
        private bool _pointerHeld;
        private KeyGuideArrowState _shown = (KeyGuideArrowState)(-1);

        public event Action Clicked;

        public bool PointerHeld => _pointerHeld && _enabled;

        public static KeyGuideArrowView Create(UiFactory ui, Transform parent, KeyGuideSkin skin, bool previous) {
            var face = ui.NewImage(previous ? "Arrow_Previous" : "Arrow_Next", parent, ui.Skin.button, ui.Skin.face);
            face.raycastTarget = true;
            var view = face.gameObject.AddComponent<KeyGuideArrowView>();
            view.Build(ui, face, skin, previous);
            return view;
        }

        private void Build(UiFactory ui, Image face, KeyGuideSkin skin, bool previous) {
            _ui = ui.Skin;
            _skin = skin;
            _face = face;
            _previous = previous;
            _group = gameObject.AddComponent<CanvasGroup>();
            face.rectTransform.sizeDelta = new Vector2(Size, Size);
            _glyph = ui.NewText("Glyph", face.transform, previous ? skin.previousGlyph : skin.nextGlyph, null,
                TextAlignmentOptions.Center);
            UiFactory.Stretch(_glyph.rectTransform);
            Apply(KeyGuideArrowState.Normal, 1f);
        }

        public void SetEnabled(bool enabled) {
            _enabled = enabled;
            if (!enabled) _pointerHeld = false;
        }

        public void Apply(KeyGuideArrowState state, float alpha) {
            _group.alpha = alpha;
            if (state == _shown) return;
            _shown = state;

            var sprite = SpriteFor(state);
            if (sprite != null) {
                _face.sprite = sprite;
                _face.type = sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                // 비활성 그림이 따로 없으면 기본 그림을 흐리게
                _face.color = state == KeyGuideArrowState.Disabled && _skin.arrowDisabled == null
                    ? new Color(1f, 1f, 1f, 0.35f)
                    : Color.white;
                _face.rectTransform.localScale = new Vector3(_previous ? -1f : 1f, 1f, 1f); // 그림은 ▶ 하나, ◀은 뒤집는다
                _glyph.gameObject.SetActive(false);
                return;
            }

            // 그림이 없을 때: 바탕은 기존 버튼 스프라이트, 위에 기호
            _face.rectTransform.localScale = Vector3.one;
            _face.sprite = state == KeyGuideArrowState.Pressed ? _ui.buttonPressed : _ui.button;
            _face.color = _face.sprite != null ? Color.white : _ui.face;
            _glyph.gameObject.SetActive(true);
            _glyph.color = state == KeyGuideArrowState.Disabled ? _ui.disabled : _ui.text;
            _glyph.rectTransform.anchoredPosition =
                state == KeyGuideArrowState.Pressed ? new Vector2(1f, -1f) : Vector2.zero;
        }

        private Sprite SpriteFor(KeyGuideArrowState state) {
            if (_skin.arrowNormal == null) return null;
            switch (state) {
                case KeyGuideArrowState.Pressed: return _skin.arrowPressed != null ? _skin.arrowPressed : _skin.arrowNormal;
                case KeyGuideArrowState.Disabled:
                    return _skin.arrowDisabled != null ? _skin.arrowDisabled : _skin.arrowNormal;
                default: return _skin.arrowNormal;
            }
        }

        public void OnPointerDown(PointerEventData eventData) {
            if (eventData.button == PointerEventData.InputButton.Left && _enabled) _pointerHeld = true;
        }

        public void OnPointerUp(PointerEventData eventData) => _pointerHeld = false;

        public void OnPointerExit(PointerEventData eventData) => _pointerHeld = false;

        public void OnPointerClick(PointerEventData eventData) {
            if (eventData.button != PointerEventData.InputButton.Left || !_enabled) return;
            Clicked?.Invoke();
        }
    }
}

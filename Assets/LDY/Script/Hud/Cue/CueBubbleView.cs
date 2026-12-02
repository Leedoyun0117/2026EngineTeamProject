using LDY.Hud.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LDY.Hud {
    // 대상 위 능력 아이콘 말풍선(HUD 캔버스). pivot이 말풍선 아래 가운데이고, 대상 윗변 위로 height+bob 캔버스 픽셀 띄운다.
    [RequireComponent(typeof(RectTransform))]
    public sealed class CueBubbleView : MonoBehaviour {
        [SerializeField] private Image icon;
        [SerializeField] private GameObject keyCap;
        [SerializeField] private TMP_Text keyGlyph;
        [SerializeField] private CanvasGroup group;

        private RectTransform _rect;
        private RectTransform _parent;

        public void Show(Camera camera, HudRect target, Sprite sprite, int heightPixels, float alpha, string glyph) {
            if (!gameObject.activeSelf)
                gameObject.SetActive(true);

            if (icon != null && icon.sprite != sprite)
                icon.sprite = sprite;
            if (group != null)
                group.alpha = alpha;
            if (keyCap != null) {
                var showKey = glyph != null;
                if (keyCap.activeSelf != showKey)
                    keyCap.SetActive(showKey);
                if (showKey && keyGlyph != null && keyGlyph.text != glyph)
                    keyGlyph.text = glyph;
            }

            Place(camera, target, heightPixels);
        }

        public void Hide() {
            if (gameObject.activeSelf)
                gameObject.SetActive(false);
        }

        private void Place(Camera camera, HudRect target, int heightPixels) {
            _rect ??= (RectTransform)transform;
            _parent ??= transform.parent as RectTransform;
            if (camera == null || _parent == null)
                return;

            var screen = camera.WorldToScreenPoint(new Vector3(target.CenterX, target.Top, 0f));
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_parent, screen, null, out var local))
                return;

            _rect.localPosition = new Vector3(PixelSnap.Snap(local.x), PixelSnap.Snap(local.y) + heightPixels, 0f);
        }
    }
}

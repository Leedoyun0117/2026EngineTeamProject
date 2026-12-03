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

        private static readonly Vector3[] Corners = new Vector3[4];

        private RectTransform _rect;
        private RectTransform _parent;

        // iconBrightness: 평소 1. 멈춘 대상(C를 한 번 더 누르면 풀림)은 낮춰 "이미 쓴 상태"로 보이게 한다.
        public void Show(Camera camera, HudRect target, Sprite sprite, int heightPixels, float alpha, string glyph,
            float iconBrightness = 1f) {
            if (!gameObject.activeSelf)
                gameObject.SetActive(true);

            if (icon != null && icon.sprite != sprite)
                icon.sprite = sprite;
            if (icon != null)
                icon.color = new Color(iconBrightness, iconBrightness, iconBrightness, icon.color.a);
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

        // 말풍선이 대상 윗변 위로 차지하는 월드 크기(좌우 반폭, 윗변에서 말풍선 꼭대기까지). Overlay 캔버스 기준.
        public bool WorldExtent(Camera camera, int heightPixels, out float halfWidth, out float reach) {
            halfWidth = reach = 0f;
            _rect ??= (RectTransform)transform;
            _parent ??= transform.parent as RectTransform;
            if (camera == null || !camera.orthographic || _parent == null || camera.pixelHeight <= 0)
                return false;

            var corners = Corners;
            _rect.GetWorldCorners(corners);
            var worldPerPixel = camera.orthographicSize * 2f / camera.pixelHeight;
            var width = Mathf.Abs(corners[2].x - corners[0].x);
            var height = Mathf.Abs(corners[2].y - corners[0].y);
            halfWidth = width * 0.5f * worldPerPixel;
            reach = (heightPixels * _parent.lossyScale.y + height) * worldPerPixel;
            return true;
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

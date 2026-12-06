using UnityEngine;
using UnityEngine.UI;

namespace LDY.Ending {
    // 화면 가운데 기준 배치(UiFactory는 좌상단 기준이라 가운데 기준만 여기 둔다). 좌표는 640x360 캔버스 픽셀.
    internal static class CreditsUi {
        public static RectTransform Center(RectTransform rect, float x, float y, float width, float height) {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(Mathf.Round(x), Mathf.Round(y));
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        public static void SetAlpha(Graphic graphic, float alpha) {
            var c = graphic.color;
            if (Mathf.Approximately(c.a, alpha)) return;
            c.a = alpha;
            graphic.color = c;
        }

        public static void SetVisible(Behaviour behaviour, bool visible) {
            if (behaviour.enabled != visible) behaviour.enabled = visible;
        }

        public static void SetActive(GameObject go, bool active) {
            if (go.activeSelf != active) go.SetActive(active);
        }
    }
}

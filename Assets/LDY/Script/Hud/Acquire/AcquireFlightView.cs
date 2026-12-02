using LDY.Hud.Core;
using UnityEngine;
using UnityEngine.UI;

namespace LDY.Hud {
    // 날아가는 능력 아이콘. 위치는 부모 기준 정수 픽셀, 크기는 정수 배율(회전·보간 없음).
    public sealed class AcquireFlightView : MonoBehaviour {
        [SerializeField] private Image icon;

        public RectTransform Space => transform.parent as RectTransform;

        public void Show(Sprite sprite) {
            if (icon != null)
                icon.sprite = sprite;
            if (!gameObject.activeSelf)
                gameObject.SetActive(true);
        }

        public void Place(HudPoint local, int scale) {
            transform.localPosition = new Vector3(local.X, local.Y, 0f);
            transform.localScale = new Vector3(scale, scale, 1f);
        }

        public void Hide() {
            if (gameObject.activeSelf)
                gameObject.SetActive(false);
        }
    }
}

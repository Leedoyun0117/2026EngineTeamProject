using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LDY.Hud {
    // 화면 위 가운데 "○○ 획득!" 배너. 아이콘 + 제목 + 사용 키 안내.
    public sealed class AcquireBannerView : MonoBehaviour {
        [SerializeField] private GameObject body;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text hint;

        public void Show(Sprite sprite, string titleText, string hintText) {
            if (icon != null)
                icon.sprite = sprite;
            if (title != null)
                title.text = titleText;
            if (hint != null)
                hint.text = hintText;
            if (body != null)
                body.SetActive(true);
        }

        public void Hide() {
            if (body != null)
                body.SetActive(false);
        }

        private void Awake() => Hide();
    }
}

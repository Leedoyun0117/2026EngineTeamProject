using UnityEngine;

namespace LDY.Hud {
    // HUD 능력 칸 강조: 흰 테두리 몇 프레임 + 아이콘이 한 칸 위로 튀었다 돌아옴.
    public sealed class SlotFlashView : MonoBehaviour {
        [SerializeField] private GameObject border;
        [SerializeField] private RectTransform icon;
        [SerializeField] [Min(1)] private int bouncePixels = 1;

        private Vector2 _rest;
        private bool _resting = true;

        public RectTransform Icon => icon;

        public void Show(int frame, int flashFrames, int bounceFrames) {
            if (border != null)
                border.SetActive(frame < flashFrames);
            if (icon == null)
                return;

            if (_resting) {
                _rest = icon.anchoredPosition;
                _resting = false;
            }

            icon.anchoredPosition = _rest + (frame < bounceFrames ? new Vector2(0f, bouncePixels) : Vector2.zero);
        }

        public void End() {
            if (border != null)
                border.SetActive(false);
            if (icon != null && !_resting)
                icon.anchoredPosition = _rest;
            _resting = true;
        }

        private void OnDisable() => End();
    }
}

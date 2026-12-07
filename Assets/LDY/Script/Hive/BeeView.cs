using UnityEngine;

namespace LDY.Hive {
    // bee.aseprite fly 2프레임 교대. SpriteRenderer.color는 건드리지 않음
    // 장식 벌은 콜라이더·킬러가 꺼져 무해. 추격 벌이 될 때 SetHarmful(true)로 같이 켬
    public sealed class BeeView : MonoBehaviour {
        [SerializeField] private SpriteRenderer beeRenderer;
        [SerializeField] private Sprite[] flapSprites;
        [SerializeField] private Collider2D hitbox;
        [Tooltip("닿으면 플레이어를 죽이는 컴포넌트(NeedleKiller)")]
        [SerializeField] private Behaviour killer;

        private float _fps = 14f;
        private float _clock;

        public bool IsHarmful => hitbox != null && hitbox.enabled && killer != null && killer.enabled;

        public void Initialize(float fps, float startOffset) {
            _fps = Mathf.Max(0.1f, fps);
            _clock = startOffset;
            SetHarmful(false);
            Show();
        }

        public void SetHarmful(bool harmful) {
            if (hitbox != null)
                hitbox.enabled = harmful;
            if (killer != null)
                killer.enabled = harmful;
        }

        // 이동 방향 따라 좌우만 반전
        public void Face(float velocityX) {
            if (beeRenderer != null && Mathf.Abs(velocityX) > 0.05f)
                beeRenderer.flipX = velocityX < 0f;
        }

        private void Update() {
            _clock += Time.deltaTime;
            Show();
        }

        private void Show() {
            if (beeRenderer == null || flapSprites == null || flapSprites.Length == 0)
                return;

            var frame = (int)(_clock * _fps) % flapSprites.Length;
            beeRenderer.sprite = flapSprites[frame];
        }
    }
}

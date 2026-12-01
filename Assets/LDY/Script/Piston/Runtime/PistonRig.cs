using UnityEngine;

namespace LDY.Piston {
    // 루트 = 천장 고정점. 머리 오브젝트의 원점은 머리 윗변이라 HTY 크기 조절이 위쪽을 기준으로 줄고 는다.
    [DisallowMultipleComponent]
    public sealed class PistonRig : MonoBehaviour {
        [SerializeField] private Transform head;
        [SerializeField] private SpriteRenderer headRenderer;
        [SerializeField] private BoxCollider2D headCollider;
        [SerializeField] private SpriteRenderer rodRenderer;
        [SerializeField] private float rodWidth = 0.3f;

        public Vector2 HeadSize => headCollider != null ? headCollider.size : Vector2.zero;
        public float RodLength => head != null ? -head.localPosition.y : 0f;

        public void Bind(Transform head, SpriteRenderer headRenderer, BoxCollider2D headCollider, SpriteRenderer rodRenderer, float rodWidth) {
            this.head = head;
            this.headRenderer = headRenderer;
            this.headCollider = headCollider;
            this.rodRenderer = rodRenderer;
            this.rodWidth = rodWidth;
        }

        public void Configure(Vector2 headSize, float rodLength) {
            rodLength = Mathf.Max(0f, rodLength);
            head.localPosition = new Vector3(0f, -rodLength, 0f);
            headRenderer.drawMode = SpriteDrawMode.Tiled;
            headRenderer.tileMode = SpriteTileMode.Continuous;
            headRenderer.size = headSize;
            headCollider.size = headSize;
            headCollider.offset = new Vector2(0f, -headSize.y * 0.5f);
            rodRenderer.drawMode = SpriteDrawMode.Tiled;
            rodRenderer.tileMode = SpriteTileMode.Continuous;
            rodRenderer.size = new Vector2(rodWidth, rodLength);
        }
    }
}

using UnityEngine;

namespace LDY.Piston {
    // 루트 = 고정점(Down: 천장, Up: 바닥). 방향은 회전이 아니라 이 값(루트·머리 회전은 0)
    // 머리 원점을 고정변(Down: 윗변, Up: 아랫변)에 둬서 HTY 크기 조절이 그 변 기준으로 동작
    // Up이면 그림 flipY(원점 기준이라 원점 위쪽에 그려지고 줄무늬 면이 위로 감)
    [DisallowMultipleComponent]
    public sealed class PistonRig : MonoBehaviour {
        [SerializeField] private Transform head;
        [SerializeField] private SpriteRenderer headRenderer;
        [SerializeField] private BoxCollider2D headCollider;
        [SerializeField] private SpriteRenderer rodRenderer;
        [SerializeField] private float rodWidth = 0.3f;
        [Tooltip("Down: 천장에 매달려 아래로 찍음. Up: 바닥에서 위로 찍음. 바꾼 뒤에는 메뉴(Set Selected Piston Direction)로 다시 맞춘다")]
        [SerializeField] private PistonDirection direction = PistonDirection.Down;

        public PistonDirection Direction => direction;
        public Transform Head => head;
        public Vector2 HeadSize => headCollider != null ? headCollider.size : Vector2.zero;
        public float RodLength => head != null ? Mathf.Abs(head.localPosition.y) : 0f;

        public void Bind(Transform head, SpriteRenderer headRenderer, BoxCollider2D headCollider, SpriteRenderer rodRenderer, float rodWidth) {
            this.head = head;
            this.headRenderer = headRenderer;
            this.headCollider = headCollider;
            this.rodRenderer = rodRenderer;
            this.rodWidth = rodWidth;
        }

        public void Configure(Vector2 headSize, float rodLength) => Configure(headSize, rodLength, direction);

        public void Configure(Vector2 headSize, float rodLength, PistonDirection newDirection) {
            direction = newDirection;
            var up = newDirection == PistonDirection.Up;
            var sign = PistonAxis.Sign(newDirection);
            rodLength = Mathf.Max(0f, rodLength);

            head.localPosition = new Vector3(0f, sign * rodLength, 0f);
            headRenderer.drawMode = SpriteDrawMode.Tiled;
            headRenderer.tileMode = SpriteTileMode.Continuous;
            headRenderer.size = headSize;
            headRenderer.flipY = up;
            headCollider.size = headSize;
            headCollider.offset = new Vector2(0f, sign * headSize.y * 0.5f);

            rodRenderer.drawMode = SpriteDrawMode.Tiled;
            rodRenderer.tileMode = SpriteTileMode.Continuous;
            rodRenderer.size = new Vector2(rodWidth, rodLength);

            // 루트 직속 자식 중 머리가 아닌 그림(복제본 포함)
            foreach (Transform child in transform) {
                if (child == head) continue;
                var renderer = child.GetComponent<SpriteRenderer>();
                if (renderer == null) continue;
                renderer.flipY = up;
                if (child.GetComponent<PistonRod>() != null) renderer.size = new Vector2(renderer.size.x, rodLength);
            }
        }

        // 회전·스케일 포함. 에디터 도구가 씬 피스톤 자리 측정에 사용
        public Rect HeadWorldRect() {
            if (head == null || headCollider == null) return new Rect(transform.position, Vector2.zero);
            var t = headCollider.transform;
            var half = headCollider.size * 0.5f;
            var c = headCollider.offset;
            Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
            foreach (var corner in new[] { new Vector2(-1, -1), new Vector2(-1, 1), new Vector2(1, -1), new Vector2(1, 1) }) {
                Vector2 p = t.TransformPoint(c + Vector2.Scale(half, corner));
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }

            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
    }
}

using UnityEngine;

namespace LDY.Piston {
    // 고정점 → 머리 고정변까지 Tiled 그림 늘림(Down: 천장→머리 윗변, Up: 바닥→머리 아랫변, flipY는 PistonRig)
    // 머리 크기 변경 시 기둥 폭도 같은 비율. 길이는 머리 위치를 따라감
    // 장식용이라 콜라이더 없음
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class PistonRod : MonoBehaviour {
        [SerializeField] private Transform head;

        private SpriteRenderer _renderer;
        private float _baseWidth;
        private float _headBaseScale = 1f;

        private void Awake() {
            _renderer = GetComponent<SpriteRenderer>();
            _baseWidth = _renderer.size.x;
            if (head != null) _headBaseScale = head.localScale.y;
        }

        private void LateUpdate() {
            if (head == null) return;
            var length = Mathf.Abs(transform.position.y - head.position.y);
            var factor = PistonScale.Factor(head.localScale.y, _headBaseScale);
            _renderer.size = new Vector2(_baseWidth * factor, length);
        }
    }
}

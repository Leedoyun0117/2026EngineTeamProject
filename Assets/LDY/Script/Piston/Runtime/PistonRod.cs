using UnityEngine;

namespace LDY.Piston {
    // 고정점(이 오브젝트)에서 머리 고정변까지 Tiled 그림을 늘린다(Down: 천장→머리 윗변, Up: 바닥→머리 아랫변, 그림은 PistonRig가 flipY).
    // 확대·축소로 머리 크기가 바뀌면 기둥 폭도 같은 비율로 바뀐다(길이는 머리 위치를 따라가므로 모터가 정한 대로 늘고 준다).
    // 장식이라 콜라이더가 없다.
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

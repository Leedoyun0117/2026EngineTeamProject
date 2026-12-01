using UnityEngine;

namespace LDY.Piston {
    // 고정점(이 오브젝트)에서 머리 고정변까지 Tiled 그림을 늘린다(Down: 천장→머리 윗변, Up: 바닥→머리 아랫변, 그림은 PistonRig가 flipY).
    // 장식이라 콜라이더가 없다.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class PistonRod : MonoBehaviour {
        [SerializeField] private Transform head;

        private SpriteRenderer _renderer;

        private void Awake() {
            _renderer = GetComponent<SpriteRenderer>();
        }

        private void LateUpdate() {
            if (head == null) return;
            var length = Mathf.Abs(transform.position.y - head.position.y);
            _renderer.size = new Vector2(_renderer.size.x, length);
        }
    }
}

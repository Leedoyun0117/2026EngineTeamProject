using UnityEngine;

namespace LDY.Piston {
    // 천장 고정점(이 오브젝트)에서 머리 윗변까지 Tiled 그림을 늘린다. 장식이라 콜라이더가 없다.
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
            var length = Mathf.Max(0f, transform.position.y - head.position.y);
            _renderer.size = new Vector2(_renderer.size.x, length);
        }
    }
}

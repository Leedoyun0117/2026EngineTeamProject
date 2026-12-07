using UnityEngine;

namespace LDY.Script {
    // JJB 상호작용이 줄을 찾는 용도(트리거). 플레이어 위치 계산엔 안 씀
    [RequireComponent(typeof(EdgeCollider2D))]
    public class RopeColliderFollower : MonoBehaviour {
        private EdgeCollider2D _edge;
        private Vector2[] _local;
        private IRopePose _pose;

        private void Awake() {
            _edge = GetComponent<EdgeCollider2D>();
            _edge.isTrigger = true;
            _pose = GetComponent<IRopePose>();
        }

        private void FixedUpdate() {
            // 점 2개 미만이면 선분이 안 생김
            var points = _pose?.Points;
            if (points == null || points.Count < 2)
                return;

            if (_local == null || _local.Length != points.Count)
                _local = new Vector2[points.Count];

            for (var i = 0; i < _local.Length; i++)
                // 줄 점은 월드, 콜라이더 points는 로컬
                _local[i] = transform.InverseTransformPoint(points[i]);

            _edge.points = _local;
        }
    }
}

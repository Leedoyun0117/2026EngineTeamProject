using UnityEngine;

namespace LDY.Spider {
    // 거미 처치 전까지 플레이어가 거미 뒤(골 쪽)로 지나가지 못하게 막는 보이지 않는 벽.
    // 콜라이더의 레이어 오버라이드로 "플레이어 레이어만" 막고 나머지(상자·곰덫·벌 등)는 모두 통과시킨다.
    // 벽 오브젝트는 Ground 레이어가 아니라(Ignore Raycast 권장) 땅으로 인식되지 않아 벽을 밟고 점프할 수 없다.
    // 거미의 Defeated(onDefeated와 같은 시점에 한 번 나감)를 받아 꺼진다.
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class SpiderBlockWall : MonoBehaviour {
        // 레이어 3 = Player (ProjectSettings/TagManager). 씬 배치 메뉴가 이름으로 다시 맞춘다.
        private const int PlayerLayerDefault = 3;

        [SerializeField] private SpiderController spider;
        [Tooltip("벽의 월드 x(거미 왼쪽 경계)")]
        [SerializeField] private float wallX = 62f;
        [Tooltip("벽 아래 끝 월드 y(바닥 아래까지 충분히)")]
        [SerializeField] private float bottomY = 0f;
        [Tooltip("벽 위 끝 월드 y(천장보다 높게)")]
        [SerializeField] private float topY = 24f;
        [SerializeField] [Min(0.05f)] private float thickness = 0.5f;
        [Tooltip("이 레이어만 막는다. 나머지는 모두 통과")]
        [SerializeField] private LayerMask blockedLayers = 1 << PlayerLayerDefault;

        private readonly BlockWallGate _gate = new BlockWallGate();
        private BoxCollider2D _collider;

        public bool Blocking => _gate.Blocking;

        private void Awake() {
            _collider = GetComponent<BoxCollider2D>();
            Rebuild();
            SpiderDbg.Log($"벽 켜짐: x {wallX:0.##}, y {bottomY:0.##}~{topY:0.##}, 막는 레이어 마스크 {blockedLayers.value}");
        }

        private void OnEnable() {
            if (spider != null)
                spider.Defeated += OnSpiderDefeated;
        }

        private void OnDisable() {
            if (spider != null)
                spider.Defeated -= OnSpiderDefeated;
        }

        private void OnSpiderDefeated() {
            _gate.OnDefeated();
            if (_collider != null)
                _collider.enabled = false;

            SpiderDbg.Log("거미 처치 → 벽 해제");
        }

        private void OnValidate() {
            if (TryGetComponent(out _collider))
                Rebuild();
        }

        private void Rebuild() {
            transform.position = new Vector3(wallX, transform.position.y, transform.position.z);
            var height = Mathf.Max(0.1f, topY - bottomY);
            _collider.isTrigger = false;
            _collider.size = new Vector2(thickness, height);
            _collider.offset = new Vector2(0f, (bottomY + topY) * 0.5f - transform.position.y);
            // 매트릭스 + include − exclude 규칙: 플레이어 레이어만 include하고 그 밖은 전부 exclude.
            _collider.includeLayers = blockedLayers;
            _collider.excludeLayers = ~blockedLayers.value;
            _collider.enabled = _gate.Blocking;
        }

        private void OnDrawGizmos() {
            Gizmos.color = _gate.Blocking ? new Color(0.2f, 0.6f, 1f, 1f) : new Color(0.5f, 0.5f, 0.5f, 0.4f);
            var center = new Vector3(wallX, (bottomY + topY) * 0.5f, 0f);
            Gizmos.DrawWireCube(center, new Vector3(thickness, Mathf.Max(0.1f, topY - bottomY), 0.1f));
        }
    }
}

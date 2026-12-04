using UnityEngine;

namespace LDY.Spider {
    // 거미 처치 전까지 거미 뒤(골 쪽)로 지나가지 못하게 막는 보이지 않는 벽. 레이어 오버라이드 없이 모든 물체를 막는 단순한 고체 콜라이더다.
    // 벽 오브젝트는 Ground 레이어가 아니라(기본 Default) 땅으로 인식되지 않는다. 벽은 바닥부터 천장 위까지라 위에 설 수 없다.
    // 거미의 Defeated(onDefeated와 같은 시점에 한 번 나감)를 받아 꺼진다.
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class SpiderBlockWall : MonoBehaviour {
        [SerializeField] private SpiderController spider;
        [Tooltip("벽의 월드 x(거미 왼쪽 경계)")]
        [SerializeField] private float wallX = 63.5f;
        [Tooltip("벽 아래 끝 월드 y(바닥 아래까지 충분히)")]
        [SerializeField] private float bottomY = 0f;
        [Tooltip("벽 위 끝 월드 y(천장보다 높게)")]
        [SerializeField] private float topY = 24f;
        [SerializeField] [Min(0.05f)] private float thickness = 0.5f;

        private readonly BlockWallGate _gate = new BlockWallGate();
        private BoxCollider2D _collider;
        private SpiderController _subscribed;

        public bool Blocking => _gate.Blocking;

        private void Awake() {
            _collider = GetComponent<BoxCollider2D>();
            Rebuild();
            var groundLayer = LayerMask.NameToLayer("Ground");
            if (gameObject.layer == groundLayer) {
                SpiderDbg.Log("벽 오브젝트가 Ground 레이어라 땅으로 인식됩니다. Default로 바꿉니다.");
                gameObject.layer = 0;
            }

            SpiderDbg.Log($"벽 생성: x {wallX:0.##}, y {bottomY:0.##}~{topY:0.##}, 두께 {thickness:0.##}, 레이어 '{LayerMask.LayerToName(gameObject.layer)}', " +
                          $"고체 콜라이더 켜짐={_collider.enabled}");
        }

        private void OnEnable() {
            if (spider == null)
                spider = FindFirstObjectByType<SpiderController>(FindObjectsInactive.Include);

            if (spider == null) {
                SpiderDbg.Log("벽 연결 실패: SpiderController를 찾지 못했습니다. 처치해도 벽이 꺼지지 않습니다.");
                return;
            }

            spider.Defeated += OnSpiderDefeated;
            _subscribed = spider;
            SpiderDbg.Log($"벽 연결: 거미 '{spider.name}'의 처치 알림을 받습니다.");
        }

        private void OnDisable() {
            if (_subscribed != null)
                _subscribed.Defeated -= OnSpiderDefeated;

            _subscribed = null;
        }

        private void OnSpiderDefeated() {
            _gate.OnDefeated();
            if (_collider != null)
                _collider.enabled = false;

            SpiderDbg.Log("거미 처치 → 벽 해제(콜라이더 꺼짐)");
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
            // 단순한 고체 벽: 레이어 오버라이드를 쓰지 않는다(예전 설정이 남아 있으면 지운다).
            _collider.includeLayers = 0;
            _collider.excludeLayers = 0;
            _collider.enabled = _gate.Blocking;
        }

        private void OnDrawGizmos() {
            Gizmos.color = _gate.Blocking ? new Color(0.2f, 0.6f, 1f, 1f) : new Color(0.5f, 0.5f, 0.5f, 0.4f);
            var center = new Vector3(wallX, (bottomY + topY) * 0.5f, 0f);
            Gizmos.DrawWireCube(center, new Vector3(thickness, Mathf.Max(0.1f, topY - bottomY), 0.1f));
        }
    }
}

using LDY.Hive.Core;
using LDY.PlayerLocate;
using LDY.Spider;
using UnityEngine;

namespace LDY.Hive {
    // 로프 끝에 매달린 벌집. 팀원 로프 코드(RopeHangController)는 Assembly-CSharp라 참조할 수 없고 건드리지도 않으므로,
    // 로프가 그리는 LineRenderer(월드 좌표 점 목록)의 마지막 점을 읽어 그 자리를 따라간다.
    // 상태 전이는 HiveState(Core)가 하고, 이 컴포넌트는 물리와 그림만 맡는다. 곰덫과는 ITrapVictim 계약으로 만난다.
    // 매달린 동안만 벌집이 플레이어를 죽이고(NeedleKiller), 떨어질 때는 로프 속도를 이어받지 않고 로프 고정점의 x에서 수직으로 떨어진다.
    // 바닥에 떨어져도 깨지지 않고 그 자리에 남아 벌을 계속 내보낸다. 벌집을 없애는 것은 곰덫뿐이다.
    // 실행 순서를 로프 줄 그리기(LateUpdate)보다 뒤로 둬 같은 프레임의 최신 점을 읽는다.
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class HiveController : MonoBehaviour, ITrapVictim {
        private const string PlayerTag = PrimaryPlayerLocator.Tag;
        private const float PlayerRefreshSeconds = 0.5f;

        [SerializeField] private HiveSettings settings;
        [Tooltip("매달릴 로프의 LineRenderer. 씬에서 연결한다")]
        [SerializeField] private LineRenderer ropeLine;
        [Tooltip("로프 끝점에서 벌집 중심까지의 거리(벌집 높이의 절반)")]
        [SerializeField] private float hangOffset = 1f;
        [SerializeField] private Collider2D bodyCollider;
        [Tooltip("매달린 동안만 켜지는 사망 판정(NeedleKiller). 떨어지면 꺼진다")]
        [SerializeField] private Behaviour hangingKiller;
        [SerializeField] private BeeSwarm swarm;
        [SerializeField] private SpriteRenderer bodyRenderer;
        [SerializeField] private Sprite[] idleSprites;
        [SerializeField] private Sprite[] fallSprites;
        [SerializeField] private Sprite[] breakSprites;
        [SerializeField] private LayerMask groundMask;

        private HiveState _state;
        private SwingFilter _filter;
        private Rigidbody2D _body;
        private Transform _player;
        private float _playerRefresh;
        private float _clock;
        private float _breakClock;
        private float _hangX;
        private bool _hasHangX;
        private bool _landPending;
        private Collider2D _ignoredContact;
        private const float LandProbeMargin = 0.3f;

        public HivePhase Phase => _state.Phase;
        public bool CanBeCrushed => _state != null && _state.CanBeCrushed;

        private void Awake() {
            _body = GetComponent<Rigidbody2D>();
            _state = new HiveState(settings.ToHiveTuning());
            _filter = new SwingFilter(settings.VelocitySmoothing);
            _body.bodyType = RigidbodyType2D.Kinematic;
            _body.gravityScale = 0f;
            bodyCollider.isTrigger = true;
            swarm.Initialize(settings);
            UpdateLethal();
            if (ropeLine == null)
                Debug.LogError($"{nameof(HiveController)}: ropeLine(매달릴 로프의 LineRenderer)이 비었습니다. 매달리지 않고 제자리에 있습니다.", this);
        }

        // 곰덫이 닿으면 호출된다. 떨어지는 중이거나 바닥에 남은 벌집만 부서지고(중복 호출은 무시), 곰덫 소리는 곰덫이 낸다(여기서는 내지 않는다).
        public void Crush() {
            if (!_state.Crush())
                return;

            StopBody();
            bodyCollider.enabled = false;
            _breakClock = 0f;
            UpdateLethal();
        }

        private void LateUpdate() {
            var deltaTime = Time.deltaTime;
            if (deltaTime <= 0f)
                return;

            _clock += deltaTime;
            var angle = 0f;
            if (_state.Phase == HivePhase.Hanging && TryReadRope(out var tip, out var anchor)) {
                _filter.Step(tip.x, tip.y, deltaTime);
                angle = RopeAngle.Degrees(anchor.x, anchor.y, tip.x, tip.y);
                _hangX = DropRule.DropX(anchor.x);
                _hasHangX = true;
                var center = tip + Vector2.down * hangOffset;
                transform.position = new Vector3(center.x, center.y, transform.position.z);
                _body.position = center;
            }

            var result = _state.Tick(deltaTime, _filter.Speed, angle);
            if (result == HiveEvent.Released)
                Detach();

            var hive = (Vector2)transform.position;
            var player = _state.Swarm == SwarmMode.Chase ? FindPlayer(deltaTime) : null;
            swarm.SetMode(_state.Swarm, hive);
            swarm.Drive(hive, player != null ? (Vector2?)player.position : null, deltaTime, _state.ScatterProgress);
            UpdateLethal();
            ShowSprite(deltaTime);
        }

        private void FixedUpdate() {
            // 안전장치: 떨어지는 중인데 몸이 Dynamic이 아니면(착지 대기도 아님) 다시 떨어지게 되돌린다.
            if (_state.Phase == HivePhase.Falling && !_landPending && _body.bodyType != RigidbodyType2D.Dynamic) {
                _body.bodyType = RigidbodyType2D.Dynamic;
                _body.gravityScale = settings.GravityScale;
                _body.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;
                _body.linearVelocity = new Vector2(DropRule.HorizontalVelocity, 0f);
            }

            // 땅 접촉은 한 틱 미룬다: 같은 틱에 곰덫이 먼저 부쉈으면 곰덫에 부서진 것으로 남는다.
            if (!_landPending)
                return;

            _landPending = false;
            if (!_state.LandOnGround())
                return;

            // 깨지지 않고 착지한 자리에 남는다: 통과 가능한 트리거 그대로 두고 바닥 표면에 맞춰 고정한다.
            SnapToGround();
            _clock = 0f;
            UpdateLethal();
        }

        private void OnTriggerEnter2D(Collider2D other) {
            TryLand(other);
        }

        // 놓친 진입(겹친 채 떨어짐)도 다시 판정한다.
        private void OnTriggerStay2D(Collider2D other) {
            TryLand(other);
        }

        // 착지는 "벌집 바로 아래에 Ground가 실제로 있을 때"만 인정한다.
        // 옆·위의 Ground 레이어 물체(벽, 천장, 겹친 판)에 닿은 것만으로 멈추면 공중에 고정되기 때문이다. 인정 못 하면 계속 떨어진다.
        private void TryLand(Collider2D other) {
            if (_state.Phase != HivePhase.Falling || other.isTrigger || _landPending)
                return;

            if ((groundMask.value & (1 << other.gameObject.layer)) == 0)
                return;

            var bounds = bodyCollider.bounds;
            var hit = Physics2D.Raycast(bounds.center, Vector2.down, bounds.extents.y + LandProbeMargin, groundMask);
            if (hit.collider == null || hit.point.y > bounds.center.y) {
                if (_ignoredContact != other) {
                    _ignoredContact = other;
                    Debug.LogWarning($"{nameof(HiveController)}: '{other.name}'(Ground 레이어)에 닿았지만 벌집 아래가 아니라서 착지로 보지 않고 계속 떨어집니다.", other);
                }
                return;
            }

            StopBody();
            _landPending = true;
        }

        private bool TryReadRope(out Vector2 tip, out Vector2 anchor) {
            tip = default;
            anchor = default;
            if (ropeLine == null || ropeLine.positionCount < 2)
                return false;

            tip = ropeLine.GetPosition(ropeLine.positionCount - 1);
            anchor = ropeLine.GetPosition(0);
            return true;
        }

        // 로프에서 떨어진다: 로프 속도는 이어받지 않는다. 로프 고정점의 x로 옮겨 수직으로, 가로 속도 0·중력만으로 떨어진다.
        private void Detach() {
            if (_hasHangX) {
                var position = new Vector2(_hangX, _body.position.y);
                transform.position = new Vector3(position.x, position.y, transform.position.z);
                _body.position = position;
            }

            _body.bodyType = RigidbodyType2D.Dynamic;
            _body.gravityScale = settings.GravityScale;
            _body.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;
            _body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            _body.linearVelocity = new Vector2(DropRule.HorizontalVelocity, 0f);
            _clock = 0f;
        }

        // 착지 틱까지 바닥에 살짝 파고들 수 있어, 벌집 위에서 아래로 쏜 선이 닿는 바닥 표면에 아래쪽을 맞춘다.
        private void SnapToGround() {
            var bounds = bodyCollider.bounds;
            var hit = Physics2D.Raycast(new Vector2(bounds.center.x, bounds.max.y), Vector2.down, bounds.size.y + 2f, groundMask);
            if (hit.collider == null)
                return;

            var position = new Vector2(_body.position.x, hit.point.y + bounds.extents.y);
            transform.position = new Vector3(position.x, position.y, transform.position.z);
            _body.position = position;
        }

        private void StopBody() {
            _body.linearVelocity = Vector2.zero;
            _body.angularVelocity = 0f;
            _body.bodyType = RigidbodyType2D.Kinematic;
        }

        // 벌집 자체의 사망 판정은 매달린 동안만 켠다.
        private void UpdateLethal() {
            if (hangingKiller != null && hangingKiller.enabled != _state.IsHiveLethal)
                hangingKiller.enabled = _state.IsHiveLethal;
        }

        private Transform FindPlayer(float deltaTime) {
            _playerRefresh -= deltaTime;
            if (_player != null && _player.gameObject.activeInHierarchy)
                return _player;

            if (_playerRefresh > 0f)
                return null;

            _playerRefresh = PlayerRefreshSeconds;
            var found = PrimaryPlayerLocator.Find(this);
            _player = found != null && found.CompareTag(PlayerTag) ? found.transform : null;
            return _player;
        }

        private void ShowSprite(float deltaTime) {
            switch (_state.Phase) {
                case HivePhase.Hanging:
                    SetSprite(Loop(idleSprites, _clock, settings.IdleFps));
                    break;
                case HivePhase.Falling:
                    SetSprite(Loop(fallSprites, _clock, 1f));
                    break;
                case HivePhase.Grounded:
                    SetSprite(Loop(idleSprites, _clock, settings.IdleFps));
                    break;
                default:
                    _breakClock += deltaTime;
                    SetSprite(Once(breakSprites, _breakClock, settings.BreakFps));
                    break;
            }
        }

        private void SetSprite(Sprite sprite) {
            if (bodyRenderer != null && sprite != null && bodyRenderer.sprite != sprite)
                bodyRenderer.sprite = sprite;
        }

        private static Sprite Loop(Sprite[] frames, float clock, float fps) {
            if (frames == null || frames.Length == 0)
                return null;

            return frames[(int)(clock * fps) % frames.Length];
        }

        private static Sprite Once(Sprite[] frames, float clock, float fps) {
            if (frames == null || frames.Length == 0)
                return null;

            return frames[Mathf.Min(frames.Length - 1, (int)(clock * fps))];
        }
    }
}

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
        private int BreakFrames => breakSprites == null ? 0 : breakSprites.Length;
        private Transform _player;
        private float _playerRefresh;
        private float _clock;
        private float _breakClock;
        private float _hangX;
        private bool _hasHangX;
        private float _trapTopY;
        private bool _hasTrapTop;
        private bool _vanishing;
        private const float CastInset = 0.02f;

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
            // 벌 소리 루프는 런타임에 붙인다(프리팹 수정 없음).
            if (!TryGetComponent<HiveBuzz>(out var buzz))
                buzz = gameObject.AddComponent<HiveBuzz>();
            buzz.Bind(this, swarm);
            UpdateLethal();
            if (ropeLine == null)
                Debug.LogError($"{nameof(HiveController)}: ropeLine(매달릴 로프의 LineRenderer)이 비었습니다. 매달리지 않고 제자리에 있습니다.", this);
        }

        // 곰덫이 닿으면 호출된다. 떨어지는 중이거나 바닥에 남은 벌집만 부서지고(중복 호출은 무시), 곰덫 소리는 곰덫이 낸다(여기서는 내지 않는다).
        public void Crush() {
            if (!_state.Crush())
                return;

            // 곰덫 윗면에서 부서지는 모습을 보이도록, 곰덫 속으로 파고들었으면 아래 끝이 윗면에 오게 올린다.
            var bounds = bodyCollider.bounds;
            var lift = 0f;
                if (_hasTrapTop) {
                lift = TrapContactRule.LiftToTop(bounds.min.y, _trapTopY);
                if (lift > 0f)
                    MoveBy(new Vector2(0f, lift));
            }

            HiveDbg.Log($"부서짐: 벌집 아래 끝 y {bounds.min.y + lift:0.###} / 곰덫 윗면 y {(_hasTrapTop ? _trapTopY.ToString("0.###") : "(없음)")} / 위치 ({transform.position.x:0.##},{transform.position.y:0.##})");
            StopBody();
            bodyCollider.enabled = false;
            _breakClock = 0f;
            UpdateLethal();
        }

        // 곰덫이 닿았을 때 MouseTrap이 먼저 묻는다: 벌집 콜라이더 아래 끝이 곰덫 트리거 위 끝까지 내려왔을 때만 부순다.
        public bool AcceptsTrap(Collider2D trapTrigger) {
            if (!CanBeCrushed || trapTrigger == null || !bodyCollider.enabled)
                return false;

            var bottom = bodyCollider.bounds.min.y;
            var top = trapTrigger.bounds.max.y;
            var accepted = TrapContactRule.BottomReachesTop(bottom, top, settings.TrapTouchTolerance);
            if (accepted) {
                _trapTopY = top;
                _hasTrapTop = true;
            }

            HiveDbg.Log($"곰덫 접촉 검사: 벌집 아래 끝 y {bottom:0.###} / 곰덫 윗면 y {top:0.###} → {(accepted ? "부숨" : "아직 위(무시)")}");
            return accepted;
        }

        private void MoveBy(Vector2 delta) {
            var position = _body.position + delta;
            transform.position = new Vector3(position.x, position.y, transform.position.z);
            _body.position = position;
        }

        private void LateUpdate() {
            var deltaTime = Time.deltaTime;
            if (deltaTime <= 0f)
                return;

            _clock += deltaTime;
            if (_state.Phase == HivePhase.Crushed && !_vanishing && BreakCleanup.IsDone(_breakClock, BreakFrames, settings.BreakFps, settings.BreakLingerSeconds)) {
                _vanishing = true;
                HiveDbg.Log("부서진 뒤 정리: 벌집을 없앱니다");
                Destroy(gameObject);
                return;
            }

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
            // 안전장치: 떨어지는 중인데 몸이 Dynamic이 아니면 다시 떨어지게 되돌린다.
            if (_state.Phase == HivePhase.Falling && _body.bodyType != RigidbodyType2D.Dynamic) {
                _body.bodyType = RigidbodyType2D.Dynamic;
                _body.gravityScale = settings.GravityScale;
                _body.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;
                _body.linearVelocity = new Vector2(DropRule.HorizontalVelocity, 0f);
            }

            if (_state.Phase == HivePhase.Falling)
                TryLandOnGround();
        }

        // 바닥 착지: 벌집 콜라이더 아래 끝에서 아래로 쏜 캐스트가 '이번 물리 틱 이동량 + 여유' 안에서 Ground를 찾았을 때만 인정한다.
        // 공중에서 옆·위의 Ground에 닿은 것은 착지가 아니다.
        private void TryLandOnGround() {
            var bounds = bodyCollider.bounds;
            var distance = GroundCastRule.CastDistance(_body.linearVelocity.y, Time.fixedDeltaTime, settings.GroundCastMargin);
            var filter = new ContactFilter2D { useLayerMask = true, layerMask = groundMask, useTriggers = false };
            var origin = new Vector2(bounds.center.x, bounds.min.y + CastInset);
            var size = new Vector2(bounds.size.x * 0.9f, 0.02f);
            var count = Physics2D.BoxCast(origin, size, 0f, Vector2.down, filter, _castHits, distance + CastInset);
            var best = -1;
            for (var i = 0; i < count; i++)
                if (best < 0 || _castHits[i].point.y > _castHits[best].point.y)
                    best = i;

            if (best < 0)
                return;

            var groundY = _castHits[best].point.y;
            var gap = bounds.min.y - groundY;
            if (!GroundCastRule.Lands(true, gap, distance))
                return;

            if (!_state.LandOnGround())
                return;

            // 깨지지 않고 착지한 자리에 남는다: 통과 가능한 트리거 그대로 두고 아래 끝을 바닥 표면에 맞춰 고정한다.
            var speed = _body.linearVelocity.y;
            StopBody();
            MoveBy(new Vector2(0f, -GroundCastRule.DropToGround(bounds.min.y, groundY)));
            HiveDbg.Log($"착지: 벌집 아래 끝 y {bounds.min.y:0.###} → 바닥 y {groundY:0.###} (캐스트 거리 {distance:0.###}, 속도 {speed:0.##})");
            _clock = 0f;
            UpdateLethal();
        }

        private readonly RaycastHit2D[] _castHits = new RaycastHit2D[8];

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

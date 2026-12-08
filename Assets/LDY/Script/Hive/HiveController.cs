using LDY.Hive.Core;
using LDY.PlayerLocate;
using LDY.Spider;
using UnityEngine;

namespace LDY.Hive {
    // 로프 끝 벌집. 팀원 로프 코드(RopeHangController)는 Assembly-CSharp라 참조 불가 + 수정 안 함 →
    // 로프 LineRenderer(월드 좌표 점 목록)의 마지막 점을 읽어서 따라감
    // 상태 전이는 HiveState, 여기선 물리·그림만. 곰덫과는 ITrapVictim 계약으로 연결
    // 매달린 동안만 접촉 사망(NeedleKiller). 낙하 시 로프 속도는 버리고 고정점 x에서 수직 낙하
    // 바닥에 떨어져도 안 깨지고 남아서 벌 생성. 제거는 곰덫뿐
    // 같은 프레임 최신 점을 읽으려고 로프 그리기(LateUpdate)보다 실행 순서를 뒤로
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
            // 프리팹 수정 없이 런타임 부착
            if (!TryGetComponent<HiveBuzz>(out var buzz))
                buzz = gameObject.AddComponent<HiveBuzz>();
            buzz.Bind(this, swarm);
            UpdateLethal();
            if (ropeLine == null)
                Debug.LogError($"{nameof(HiveController)}: ropeLine(매달릴 로프의 LineRenderer)이 비었습니다. 매달리지 않고 제자리에 있습니다.", this);
        }

        // 곰덫 접촉 시 호출. 낙하 중·바닥 잔류만 파괴(중복 호출 무시), 곰덫 소리는 곰덫 쪽에서 냄
        public void Crush() {
            if (!_state.Crush())
                return;

            // 곰덫 윗면에서 부서지는 모습이 보이게, 파고들었으면 하단을 윗면까지 올림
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

        // MouseTrap이 먼저 확인: 벌집 하단이 곰덫 트리거 상단까지 내려왔을 때만 파괴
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
            // 안전장치: 낙하 중인데 Dynamic이 아니면 다시 낙하하도록 복구
            if (_state.Phase == HivePhase.Falling && _body.bodyType != RigidbodyType2D.Dynamic) {
                _body.bodyType = RigidbodyType2D.Dynamic;
                _body.gravityScale = settings.GravityScale;
                _body.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;
                _body.linearVelocity = new Vector2(DropRule.HorizontalVelocity, 0f);
            }

            if (_state.Phase == HivePhase.Falling)
                TryLandOnGround();
        }

        // 벌집 하단에서 아래로 쏜 캐스트가 '이번 물리 틱 이동량 + 여유' 안에서 Ground를 찾았을 때만 착지
        // 공중에서 옆·위 Ground에 닿은 건 착지 아님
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

            // 깨지지 않고 착지 자리에 남음: 통과 가능 트리거 유지 + 하단을 바닥 표면에 맞춰 고정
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

        // 로프 속도는 버림. 고정점 x로 옮겨 가로 속도 0 + 중력만으로 수직 낙하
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

        // 벌집 자체 판정은 매달린 동안만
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

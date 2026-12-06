using System;
using UnityEngine;
using UnityEngine.Events;

namespace LDY.Spider {
    // 조립과 틱 전달만 한다. 상태는 SpiderBrain, 바늘 경로는 LegChoreographer, 발 걸음은 FootPlanter가 정한다.
    public sealed class SpiderController : MonoBehaviour, ITrapVictim {
        private const float FootSnapRise = 2f;

        // 기본값이 true라, 이 필드가 없는 기존 프리팹·씬 인스턴스도 고정으로 동작한다. 예전처럼 플레이어를 따라 움직이게 하려면 끈다.
        [SerializeField] private bool pinnedInPlace = true;
        [SerializeField] private SpiderSettings settings;
        [SerializeField] private SpiderLeg[] legs;
        [SerializeField] private SpiderBodyView bodyView;
        [SerializeField] private TelegraphMarker marker;
        [SerializeField] private LayerMask groundMask;
        [SerializeField] private BoxCollider2D combatZone;
        [Header("Attack Zone (고정 모드)")]
        [Tooltip("켜면 고정 모드의 공격 조건이 '플레이어가 아래 공격 구역 안에 있음'이 된다. 사거리 밖 목표는 닿는 곳까지만 찍는다")]
        [SerializeField] private bool useAttackZone = true;
        [Tooltip("공격 구역의 왼쪽 아래 모서리(월드 좌표)")]
        [SerializeField] private Vector2 zoneMin = new Vector2(60f, 2f);
        [Tooltip("공격 구역의 오른쪽 위 모서리(월드 좌표)")]
        [SerializeField] private Vector2 zoneMax = new Vector2(63.5f, 3.6f);
        [Tooltip("구역에 처음 들어온 뒤 첫 공격(예고 표시)까지 기다리는 시간(초). 구역을 벗어나면 다시 센다")]
        [SerializeField] [Min(0f)] private float zoneEntryDelay = 0.4f;
        [Tooltip("완전히 펴진 다리 끝을 피하는 여유(월드 거리)")]
        [SerializeField] [Min(0f)] private float reachMargin = 0.1f;
        [SerializeField] private UnityEvent onDefeated;
        [SerializeField] private UnityEvent onStabImpact;
        [SerializeField] private UnityEvent onHurt;

        private SpiderBrain _brain;
        private LegChoreographer _choreographer;
        private FootPlanter _planter;
        private BodyTracker _tracker;
        private ImpactBounce _impact;
        private readonly SmoothedValue _lean = new SmoothedValue();
        private IPlayerLocator _locator;
        private Vec2[] _desired;
        private Vec2[] _tips;
        private float[] _originalRestX;
        private float[] _restOffsetX;
        private float[] _socketX;
        private float _baseY;
        private float _playerX;
        private float _recoilDirection;
        private float _anchorX;
        private readonly SpiderVitality _vitality = new SpiderVitality();
        private Collider2D _bodyHit;
        private SpriteRenderer[] _fadeRenderers;
        private Color[] _fadeColors;
        private bool _fadeAlpha;
        private float _deathElapsed;
        private readonly DefeatLatch _defeat = new DefeatLatch();
        private float[] _legHorizontal;
        private float _playerY;
        private bool _hasPlayer;
        private int _facing;
        private bool _inZone;
        private bool _zoneGated;
        private ZoneEntryGate _entryGate = new ZoneEntryGate(0.4f);
        private LifeTuning _life;
        private RestepClock _restep;
        private float _lifeTime;

        public bool IsPinned => pinnedInPlace;
        public bool IsDead => _vitality.IsDead;
        public bool AcceptsTrap(Collider2D trapTrigger) => CanBeCrushed;
        public bool CanBeCrushed => _vitality.CanBeKilled(_brain != null && _brain.IsFleeing);

        public event Action Defeated;
        public event Action StabImpact;
        public event Action Hurt;

        private void Awake() {
            var probe = new Physics2DGroundProbe(groundMask);
            _locator = new TagPlayerLocator();
            foreach (var leg in legs) {
                leg.Initialize(settings.TipRadius);
                leg.SeverRequested += OnSeverRequested;
            }

            _life = settings.ToLifeTuning();
            _restep = new RestepClock(_life.RestepMin, _life.RestepMax, () => UnityEngine.Random.value);
            _zoneGated = pinnedInPlace && useAttackZone;
            _entryGate = new ZoneEntryGate(zoneEntryDelay, settings.ZoneExitGrace);
            var config = settings.ToBrainConfig(legs.Length, CurrentZone());
            config.Pinned = pinnedInPlace;
            config.ZoneGated = _zoneGated;
            if (_zoneGated) {
                _legHorizontal = MeasureReach(probe);
                config.LegHorizontal = _legHorizontal;
            }
            _brain = new SpiderBrain(config, () => UnityEngine.Random.value * 2f - 1f);
            _anchorX = transform.position.x;
            if (pinnedInPlace && TryGetComponent<Rigidbody2D>(out var pinBody))
                pinBody.bodyType = RigidbodyType2D.Kinematic;
            _choreographer = new LegChoreographer(_brain, probe, settings.ToAttackMotion());
            _planter = new FootPlanter(legs.Length, settings.StepThreshold, settings.StepTime, settings.StepHeight);
            _tracker = new BodyTracker(transform.position.x, settings.FollowMaxSpeed, settings.FollowAcceleration);
            _impact = new ImpactBounce(settings.ImpactAmplitude, settings.ImpactDuration);
            _baseY = transform.position.y;
            _playerX = transform.position.x;

            bodyView.Initialize(settings);
            _bodyHit = bodyView.CreateHitbox();
            marker.Initialize(settings.MarkerBlinkHz, settings.MarkerStartScale);
            CaptureFeet(probe);
            _brain.StateChanged += OnStateChanged;
            _brain.Defeated += OnBrainDefeated;
            SpiderDbg.Log($"시작: 고정={pinnedInPlace} 구역판정={_zoneGated} 구역=({zoneMin.x},{zoneMin.y})~({zoneMax.x},{zoneMax.y}) 위치=({transform.position.x:0.##},{transform.position.y:0.##})");
        }

        // 다리마다 소켓에서 바닥까지 실제로 닿는 가로 거리를 잰다(소켓 아래 바닥을 Physics2D로 찾음).
        private float[] MeasureReach(IGroundProbe probe) {
            var result = new float[legs.Length];
            for (var i = 0; i < legs.Length; i++) {
                var socket = legs[i].Socket;
                if (!probe.TryGetGroundY(socket.X, socket.Y, out var groundY)) {
                    result[i] = float.PositiveInfinity;
                    SpiderDbg.Log($"다리{i}: 소켓 아래 바닥을 못 찾음 → 가로 제한 없음");
                    continue;
                }

                var drop = socket.Y - groundY;
                result[i] = ReachGeometry.Horizontal(legs[i].Length, drop, reachMargin);
                SpiderDbg.Log($"다리{i}: 길이 {legs[i].Length:0.###} 소켓 높이-바닥 {drop:0.###} → " +
                              (result[i] < 0f ? "바닥에 닿지 못함" : $"소켓 x {socket.X:0.##} 기준 가로 ±{result[i]:0.##}까지 닿음"));
            }

            return result;
        }

        private void FixedUpdate() {
            var deltaTime = Time.fixedDeltaTime;
            if (_vitality.IsDead) {
                TickDeath(deltaTime);
                return;
            }

            _hasPlayer = _locator.TryGetPosition(out var x, out var y);
            if (_hasPlayer) {
                _playerX = x;
                _playerY = y;
            }

            UpdateZone(deltaTime);

            // 고정이면 추적기를 돌리지 않아 _tracker.X가 배치 x에 머문다. 위치도 매 틱 배치 위치로 되돌린다.
            if (!pinnedInPlace)
                _tracker.Step(deltaTime, BodyGoalX(), _brain.IsStriking || _brain.IsFleeing);
            transform.position = new Vector3(PinRule.BodyX(pinnedInPlace, _anchorX, _tracker.X), _baseY,
                transform.position.z);

            // 몸 그림은 항상 플레이어 쪽을 본다(공격도 플레이어 쪽으로 찍으므로 방향이 맞는다).
            if (_hasPlayer) {
                _facing = BodyFacing.Next(_facing, _playerX, transform.position.x, BodyFacing.DeadZone);
                bodyView.Face(_facing);
            }

            for (var i = 0; i < legs.Length; i++)
                _socketX[i] = legs[i].Socket.X;

            _brain.Tick(deltaTime, _playerX, _tracker.X, _socketX);
            var rise = RiseOffset();
            _lifeTime += deltaTime;
            var life = LifeBodyOffset();
            var offset = new Vector2(RecoilOffset() + life.X, rise + _impact.Step(deltaTime) + life.Y);
            bodyView.Tick(deltaTime, offset, _lean.Step(LeanTarget(), settings.LeanRate, deltaTime), _brain.State,
                _brain.Elapsed);

            PlaceFeet(deltaTime);
            ApplyRestLegLife(deltaTime);
            DriveAttackLeg(deltaTime);
            FlailRemainingLegs();
            DriveLegs();
            marker.Tick(deltaTime, _choreographer.ShowsMarker, _choreographer.TargetPoint, _choreographer.MarkerGrowth);
        }

        private AttackZone Zone => new AttackZone(zoneMin.x, zoneMin.y, zoneMax.x, zoneMax.y);

        private void UpdateZone(float deltaTime) {
            var inside = _hasPlayer && Zone.Contains(_playerX, _playerY);
            if (inside != _inZone) {
                _inZone = inside;
                SpiderDbg.Log(inside
                    ? $"공격 구역 진입: 플레이어 ({_playerX:0.##},{_playerY:0.##})"
                    : $"공격 구역 이탈: 플레이어 ({_playerX:0.##},{_playerY:0.##})");
            }

            // 구역에 처음 들어온 뒤 대기 시간이 지나야 공격을 시작한다.
            _brain.PlayerInZone = _entryGate.Step(inside, deltaTime);
        }

        // 제자리 고정일 때만: 숨쉬기·좌우 흔들림에 공격 예고 중 웅크림과 찍는 순간의 튕김을 더하고, 합이 한계를 넘지 않게 한다.
        private Vec2 LifeBodyOffset() {
            if (!pinnedInPlace || _brain.IsFleeing || _brain.State == SpiderState.Hurt)
                return Vec2.Zero;

            var idle = LifeMotion.Idle(_lifeTime, _life);
            var attackY = LifeMotion.AttackY(_brain.State, _brain.Progress, _brain.Elapsed, _life);
            return LifeMotion.Clamp(new Vec2(idle.X, idle.Y + attackY), _life.MaxOffset);
        }

        private bool IsResting => pinnedInPlace && (_brain.State == SpiderState.Idle || _brain.State == SpiderState.Aim);

        // 쉬는 동안: 다리마다 다른 박자로 발끝을 살짝 들었다 놓고, 가끔(3~6초) 한 다리씩 발 위치를 옮겨 딛는다.
        private void ApplyRestLegLife(float deltaTime) {
            if (!IsResting)
                return;

            for (var i = 0; i < legs.Length; i++) {
                if (_planter.PhaseOf(i) != LegPhase.Planted || !_brain.IsLegAlive(i))
                    continue;

                var tip = _tips[i];
                _tips[i] = new Vec2(tip.X, tip.Y + LifeMotion.ToeLift(_lifeTime, i, _life));
            }

            if (!_restep.Step(deltaTime, true, () => UnityEngine.Random.value))
                return;

            var leg = UnityEngine.Random.Range(0, legs.Length);
            if (!_brain.IsLegAlive(leg))
                return;

            var shift = (UnityEngine.Random.value * 2f - 1f) * _life.RestepShift;
            var target = new Vec2(_tracker.X + _restOffsetX[leg] + shift, _planter.Planted(leg).Y);
            if (_planter.TryStepTo(leg, target))
                SpiderDbg.Log($"발 옮겨 딛기: 다리{leg} → x {target.X:0.##} (원래 자리에서 {shift:0.##})");
        }

        private CombatZone CurrentZone() {
            if (combatZone == null)
                return default;

            var center = combatZone.transform.TransformPoint(combatZone.offset).x;
            var halfWidth = combatZone.size.x * 0.5f * Mathf.Abs(combatZone.transform.lossyScale.x);
            return new CombatZone(center - halfWidth, center + halfWidth);
        }

        private float BodyGoalX() {
            return _brain.State == SpiderState.Reposition ? _brain.BodyGoalX : _tracker.X;
        }

        private void CaptureFeet(IGroundProbe probe) {
            var feet = new Vec2[legs.Length];
            _desired = new Vec2[legs.Length];
            _tips = new Vec2[legs.Length];
            _originalRestX = new float[legs.Length];
            _restOffsetX = new float[legs.Length];
            _socketX = new float[legs.Length];
            for (var i = 0; i < legs.Length; i++) {
                var foot = legs[i].RestFoot();
                if (probe.TryGetGroundY(foot.X, foot.Y + FootSnapRise, out var groundY))
                    foot = new Vec2(foot.X, groundY);

                feet[i] = foot;
                _originalRestX[i] = foot.X - transform.position.x;
                _restOffsetX[i] = _originalRestX[i];
                _socketX[i] = legs[i].Socket.X;
            }

            _planter.Initialize(feet);
            for (var i = 0; i < legs.Length; i++)
                _tips[i] = feet[i];
        }

        private void PlaceFeet(float deltaTime) {
            if (_brain.IsFleeing) {
                TuckLegs();
                return;
            }

            for (var i = 0; i < legs.Length; i++)
                _desired[i] = new Vec2(_tracker.X + _restOffsetX[i], _planter.Planted(i).Y);

            _planter.SetBusy(_brain.HasActiveLeg ? _brain.ActiveLeg : -1);
            _planter.Step(deltaTime, _desired);
            for (var i = 0; i < legs.Length; i++)
                _tips[i] = _planter.Current(i);
        }

        private void TuckLegs() {
            var tuck = LegTuck.Progress(_brain.Progress, settings.FleeTuckShare);
            for (var i = 0; i < legs.Length; i++) {
                var hang = legs[i].Socket - new Vec2(0f, settings.FleeTuckHang);
                _tips[i] = LegTuck.Tip(_planter.Planted(i), hang, tuck);
            }
        }

        private void DriveAttackLeg(float deltaTime) {
            var leg = _brain.ActiveLeg;
            if (!_brain.HasActiveLeg || !_brain.IsLegAlive(leg))
                return;

            if (_choreographer.TryStep(deltaTime, _tips[leg], _planter.Planted(leg), out var tip))
                _tips[leg] = tip;
        }

        private void FlailRemainingLegs() {
            if (_brain.State != SpiderState.Hurt)
                return;

            for (var i = 0; i < legs.Length; i++) {
                if (!_brain.IsLegAlive(i))
                    continue;

                var degrees = LegFlail.Degrees(_brain.Progress, _brain.Elapsed, settings.FlailDegrees,
                    settings.FlailHertz, i * 1.3f);
                _tips[i] = LegFlail.Rotate(_tips[i], legs[i].Socket, degrees);
            }
        }

        private void DriveLegs() {
            for (var i = 0; i < legs.Length; i++) {
                if (legs[i].IsCut)
                    continue;

                legs[i].SetNeedleActive(_brain.IsStriking && i == _brain.ActiveLeg);
                legs[i].Apply(_tips[i]);
            }
        }

        private float RiseOffset() {
            switch (_brain.State) {
                case SpiderState.Flee: return settings.FleeDistance * Easing.EaseIn(_brain.Progress);
                case SpiderState.Gone: return settings.FleeDistance;
                default: return 0f;
            }
        }

        private float RecoilOffset() {
            if (_brain.State != SpiderState.Hurt)
                return 0f;

            var progress = _brain.Elapsed / settings.HurtRecoilTime;
            return PinRule.Recoil(pinnedInPlace, _recoilDirection * settings.HurtRecoil * Easing.Pulse(progress));
        }

        // 플레이어 쪽으로 몸을 약간 기울인다(가까울수록 더). 도망·피격 중에는 하지 않는다.
        private float LookLean() {
            if (!pinnedInPlace || !_hasPlayer || _brain.IsFleeing || _brain.State == SpiderState.Hurt)
                return 0f;

            return LifeMotion.LookLean(_playerX, _tracker.X, _life.LookRange, _life.LookLeanDegrees);
        }

        private float LeanTarget() {
            var leg = _brain.ActiveLeg;
            if (!_brain.IsLegAlive(leg))
                return LookLean();

            var attack = BodyPose.LeanTarget(_brain.State, legs[leg].Socket.X - _tracker.X, settings.LeanDegrees);
            return attack != 0f ? attack : LookLean();
        }

        private void OnStateChanged(SpiderState state) {
            // 구역 밖에서 Idle↔Aim이 계속 도는 것은 기록하지 않는다(진입/이탈 로그로 충분).
            if (!(_zoneGated && !_inZone && (state == SpiderState.Idle || state == SpiderState.Aim)))
                SpiderDbg.Log($"상태 → {state} (이유: {(string.IsNullOrEmpty(_brain.LastReason) ? "-" : _brain.LastReason)}) 플레이어 ({_playerX:0.##},{_playerY:0.##}) 구역안={_inZone}");
            if (state == SpiderState.Stab)
                SpiderDbg.Log($"찍기 목표 지점: 다리{_brain.ActiveLeg} → ({_choreographer.TargetPoint.X:0.##},{_choreographer.TargetPoint.Y:0.##}) 플레이어 x {_playerX:0.##}");
            if (state == SpiderState.Stuck) {
                _impact.Trigger();
                StabImpact?.Invoke();
                onStabImpact?.Invoke();
            }
            else if (state == SpiderState.Hurt) {
                BeginHurt();
            }
        }

        private void BeginHurt() {
            var leg = _brain.ActiveLeg;
            _recoilDirection = leg >= 0 && legs[leg].Socket.X >= _tracker.X ? -1f : 1f;
            Hurt?.Invoke();
            onHurt?.Invoke();
        }

        private void OnSeverRequested(SpiderLeg leg) {
            var index = Array.IndexOf(legs, leg);
            if (!_brain.Sever(index))
                return;

            _planter.Cut(index);
            leg.Cut(settings.PieceLifetime);
            StanceLayout.Spread(_originalRestX, _brain.LegAlive, _restOffsetX);
        }

        // 곰덫이 몸에 닿았을 때. 한 번만 죽고, 도망 중이면 무시한다.
        public void Crush() {
            if (!_vitality.TryKill(_brain.IsFleeing))
                return;

            SpiderDbg.Log("곰덫 몸 접촉으로 처치");
            RaiseDefeated("곰덫 몸 접촉");

            _bodyHit.enabled = false;
            foreach (var leg in legs)
                leg.Disarm();

            marker.Hide();
            _fadeRenderers = GetComponentsInChildren<SpriteRenderer>(true);
            _fadeColors = new Color[_fadeRenderers.Length];
            for (var i = 0; i < _fadeRenderers.Length; i++)
                _fadeColors[i] = _fadeRenderers[i].color;

            // 죽음 그림이 없으면 몸 스프라이트를 그대로 두고 알파만 줄인다(그림 필요).
            _fadeAlpha = !bodyView.ShowDeath();
            Hurt?.Invoke();
            onHurt?.Invoke();
        }

        private void TickDeath(float deltaTime) {
            _deathElapsed += deltaTime;
            var alpha = DeathFade.Alpha(_deathElapsed, settings.DeathHold, settings.DeathFade);
            for (var i = 0; i < _fadeRenderers.Length; i++) {
                if (_fadeRenderers[i] == null)
                    continue;

                var color = _fadeColors[i];
                color.a *= _fadeAlpha ? alpha : 1f;
                _fadeRenderers[i].color = color;
            }

            if (DeathFade.IsDone(_deathElapsed, settings.DeathHold, settings.DeathFade))
                Destroy(gameObject);
        }

        private void OnBrainDefeated() {
            SpiderDbg.Log("도망 완료로 처치");
            RaiseDefeated("도망 완료");
            gameObject.SetActive(false);
        }

        // 어느 경로로 오든 처치 알림은 한 번만 나간다.
        private void RaiseDefeated(string reason) {
            if (!_defeat.TryRaise()) {
                SpiderDbg.Log($"처치 알림 중복 무시({reason})");
                return;
            }

            Defeated?.Invoke();
            onDefeated?.Invoke();
        }

        private void OnDrawGizmos() {
            if (!(pinnedInPlace && useAttackZone))
                return;

            var zone = Zone;
            var center = new Vector3((zone.MinX + zone.MaxX) * 0.5f, (zone.MinY + zone.MaxY) * 0.5f, 0f);
            var size = new Vector3(zone.MaxX - zone.MinX, zone.MaxY - zone.MinY, 0.1f);
            Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.15f);
            Gizmos.DrawCube(center, size);
            Gizmos.color = new Color(1f, 0.3f, 0.2f, 1f);
            Gizmos.DrawWireCube(center, size);
        }
    }
}

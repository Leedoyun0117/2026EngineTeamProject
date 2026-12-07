using System.Collections.Generic;
using LDY.PlayerLocate;
using UnityEngine;

namespace LDY.Script {
    // 렌더러/콜라이더가 컨트롤러 전체를 몰라도 되게 분리
    public interface IRopePose {
        IReadOnlyList<Vector2> Points { get; }
    }

    // RopeInteractable이 JJB 상호작용에서 호출
    public interface IRopeGrabber {
        bool TryGrab();
    }

    // 조립 담당. 입력 → 진자 → 줄 시뮬레이션 → 플레이어 몸 순서만 지휘, 계산은 Logic에 위임
    [DisallowMultipleComponent]
    public class RopeHangController : MonoBehaviour, IRopePose, IRopeGrabber {
        // 이 값 넘는 세로 입력부터 오르내림 포즈
        private const float ClimbPoseThreshold = 0.1f;

        // 없으면 이 오브젝트 위치
        [SerializeField] private Transform anchor;
        [SerializeField] private RopeSettings settings;
        // 비우면 Player 태그 본체를 PrimaryPlayerLocator로 탐색
        [SerializeField] private Rigidbody2D player;

        private IPlayerBody _body;
        private ReleaseGate _gate;
        // Alt와 공유
        private SuspendRequestHub _hub;
        private bool _hanging;
        // JJB 입력과 별개
        private RopeInput _input;
        private ClimbSway _sway;
        private Pendulum _pendulum;
        private IRopeAngleSink _angleSink;
        private IRopeGripSource _gripSource;
        private GripSolver _grip;
        private IPlayerPoseSink _pose;
        // 시각용이라 플레이어 위치에 영향 없음
        private RopeSimulation _rope;
        private HoldSlot _slot;
        // 각도, 각속도, anchor로부터 거리 s
        private PendulumState _state;

        public IReadOnlyList<Vector2> Points => _rope?.Points;

        private Vector2 Anchor => anchor != null ? (Vector2)anchor.position : (Vector2)transform.position;

        private void Awake() {
            if (player == null) {
                var found = PrimaryPlayerLocator.Find(this);
                player = found != null ? found.GetComponent<Rigidbody2D>() : null;
            }

            if (player == null || settings == null) {
                Debug.LogError($"{nameof(RopeHangController)}: player 또는 settings가 없습니다.", this);
                enabled = false;
                return;
            }

            _pendulum = new Pendulum(settings.Tuning);
            _sway = new ClimbSway(settings.ClimbSway);
            _gate = new ReleaseGate(settings.ReleaseInputDelay);
            _rope = new RopeSimulation(settings.Curve, settings.Damping);
            _rope.Initialize(Anchor);
            _body = new Rigidbody2DPlayerBody(player);
            _hub = PlayerSuspendHub.GetOrAdd(player.gameObject).Hub;
            _slot = PlayerRopeSlot.GetOrAdd(player.gameObject).Slot;
            _pose = player.GetComponent<IPlayerPoseSink>();
            _angleSink = player.GetComponent<IRopeAngleSink>();
            _gripSource = player.GetComponentInChildren<IRopeGripSource>();
            _grip = new GripSolver(settings.Grip);
            _input = new RopeInput();
        }

        private void OnEnable() {
            _input?.Enable();
        }

        // 매달린 채 꺼지면 정지 요청이 남아서 강제로 놓음
        private void OnDisable() {
            ForceRelease();
            _input?.Disable();
        }

        private void OnDestroy() {
            ForceRelease();
            _input?.Dispose();
        }

        // Alt로 timeScale 0이면 FixedUpdate가 안 돌아 입력이 쌓여서 비움(줄/진자 계산은 FixedUpdate라 Alt 중 자동 정지)
        private void Update() {
            if (Time.timeScale <= 0f)
                _input.Clear();
        }

        // 이미 매달렸거나 슬롯 사용 불가(다른 줄/쿨다운)면 false
        public bool TryGrab() {
            if (_rope == null || _hanging || !isActiveAndEnabled)
                return false;

            if (!_slot.TryAcquire(this, Time.time))
                return false;

            var velocity = _body.Velocity;
            var grabPoint = _rope.PrepareGrab(_body.Position);
            var requested = false;
            try {
                // 실패하면 finally에서 슬롯 롤백
                _hub.Request(this);
                requested = true;
            }
            finally {
                if (!requested)
                    _slot.Release(this, Time.time, 0f);
            }

            _state = _pendulum.CreateState(Anchor, grabPoint, velocity);
            _sway.Reset();
            _grip.Reset();
            // 같은 프레임 F 입력이 바로 놓기로 처리되는 것 방지
            _gate.MarkGrab(Time.frameCount, Time.realtimeSinceStartup);
            _hanging = true;
            return true;
        }

        // 매달림이면 Hang, 아니면 줄만 자유 시뮬레이션
        private void FixedUpdate() {
            var deltaTime = Time.fixedDeltaTime;
            var released = ReadRelease(_input.TryConsumeRelease(out var releaseFrame), releaseFrame);
            var jumped = ReadRelease(_input.TryConsumeJump(out var jumpFrame), jumpFrame);

            if (_hanging && (released || jumped))
                Release(jumped);

            if (_hanging)
                Hang(deltaTime);
            else
                _rope.Step(Anchor, deltaTime);
        }

        // ReleaseGate 통과한 놓기만 인정
        private bool ReadRelease(bool pressed, int pressFrame) {
            return _hanging && pressed && _gate.Accepts(pressFrame, Time.realtimeSinceStartup);
        }

        // 입력 → 진자 → 플레이어 위치 → 줄 → 포즈 보고
        private void Hang(float deltaTime) {
            var axis = _input.Axis;
            // A/D 흔들기 + 오를 때 반동
            var swing = axis.x + _sway.Step(axis.y, deltaTime);
            _state = _pendulum.Step(_state, new PendulumInput(swing, axis.y), deltaTime);
            var position = Pendulum.PositionOf(Anchor, _state);
            _body.Position = position;
            // 위치는 진자가 정해서 물리 속도는 0 고정
            _body.Velocity = Vector2.zero;
            _rope.StepHeld(Anchor, _state.Length, position, deltaTime, SolveGrip(position, deltaTime));
            _pose?.ReportRope(true, ToRowMove(axis.y));
        }

        // 발 없으면 null
        private FootPin? SolveGrip(Vector2 hand, float deltaTime) {
            var sample = _gripSource != null && _gripSource.TryGetSample(out var found) ? found : default;
            var result = _grip.Solve(_state.Angle, hand, sample, deltaTime);
            _angleSink?.ReportRopeAngle(result.Angle);
            return result.HasFoot ? new FootPin(result.Foot, result.FootDistance) : null;
        }

        // 정지 해제를 먼저 해야 속도가 안 지워짐(순서 바꾸지 말 것)
        private void Release(bool jump) {
            var velocity = ReleaseVelocity.Compute(_state, jump, settings.JumpReleaseBonus);
            _hanging = false;
            _rope.Release();
            _grip.Reset();
            try {
                _hub.Release(this);
            }
            finally {
                _slot.Release(this, Time.time, settings.RegrabCooldown);
                _pose?.ReportRope(false, RowMoveDirection.None);
                _body.Velocity = velocity;
            }
        }

        // 비활성/파괴용. 속도 부여 없이 정리만
        private void ForceRelease() {
            if (!_hanging)
                return;

            _hanging = false;
            _rope.Release();
            _grip.Reset();
            try {
                _hub.Release(this);
            }
            finally {
                _slot.Release(this, Time.time, settings.RegrabCooldown);
                _pose?.ReportRope(false, RowMoveDirection.None);
            }
        }

        private static RowMoveDirection ToRowMove(float vertical) {
            if (vertical > ClimbPoseThreshold)
                return RowMoveDirection.Up;

            return vertical < -ClimbPoseThreshold ? RowMoveDirection.Down : RowMoveDirection.None;
        }
    }
}

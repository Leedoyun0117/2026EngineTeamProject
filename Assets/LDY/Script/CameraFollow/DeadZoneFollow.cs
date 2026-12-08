using LDY.CameraFollow.Core;
using LDY.PlayerMotion;
using Unity.Cinemachine;
using UnityEngine;

namespace LDY.CameraFollow {
    // CinemachineFollow 대신 Body 단계. 경계는 같은 오브젝트 CinemachineConfiner2D의 Bounds 사용
    [AddComponentMenu("LDY/Camera/Dead Zone Follow")]
    [DisallowMultipleComponent]
    [CameraPipeline(CinemachineCore.Stage.Body)]
    [RequiredTarget(RequiredTargetAttribute.RequiredTargets.Tracking)]
    public sealed class DeadZoneFollow : CinemachineComponentBase {
        [SerializeField] private CameraFollowSettings settings;
        [SerializeField] private float depth = -10f;

        private readonly CameraFollowRig _rig = new CameraFollowRig();
        private CinemachineConfiner2D _confiner;
        private bool _snapRequested = true;

        public static DeadZoneFollow Active { get; private set; }

        // ZoneCameraAdjust가 넣는 구역 가중치(0~1, 이미 스무딩된 값). 0보다 크면 중심 y를 구역 목표 쪽으로
        public float ZoneWeight { get; set; }
        public float ZoneCenterY { get; set; }
        public float ZoneMargin { get; set; }

        public CameraFollowSettings Settings => CameraFollowSettings.Resolve(settings);
        public CameraFollowRig Rig => _rig;
        public ViewSize View { get; private set; }

        public override bool IsValid => enabled && FollowTarget != null;
        public override CinemachineCore.Stage Stage => CinemachineCore.Stage.Body;

        protected override void OnEnable() {
            base.OnEnable();
            Active = this;
            _snapRequested = true;
        }

        protected override void OnDisable() {
            if (Active == this)
                Active = null;
            base.OnDisable();
        }

        public void Snap() => _snapRequested = true;

        public override void MutateCameraState(ref CameraState curState, float deltaTime) {
            if (!IsValid)
                return;

            var target = FollowTargetPosition;
            var player = new Point2(target.x, target.y);
            var lens = curState.Lens;
            View = new ViewSize(lens.OrthographicSize * lens.Aspect, lens.OrthographicSize);
            var bounds = MapBounds();
            var tuning = Settings.Tuning;

            Point2 output;
            if (_snapRequested || deltaTime < 0f || !VirtualCamera.PreviousStateIsValid) {
                output = _rig.Snap(player, View, bounds, tuning);
                _snapRequested = false;
            }
            else {
                var previous = _rig.Position;
                output = _rig.Step(player, IsGrounded(), deltaTime, View, bounds, tuning);
                output = FollowSnapped(output, previous, deltaTime, bounds, tuning, target);
            }

            if (ZoneWeight > 0f)
                output = ApplyZone(output, player, bounds, tuning);

            curState.RawPosition = new Vector3(output.X, output.Y, target.z + depth);
        }

        // 추적 결과 높이만 구역 쪽으로 옮김(내부 추적 상태는 유지) → 경계 클램프 → 픽셀 스냅
        private Point2 ApplyZone(Point2 output, Point2 player, Area? bounds, FollowTuning tuning) {
            var rangeY = bounds is { } b ? AxisRange.ForCenter(b.MinY, b.MaxY, View.HalfHeight) : AxisRange.Unbounded;
            var y = ZoneCameraRules.CenterY(output.Y, ZoneCenterY, ZoneWeight, player.Y, View.HalfHeight, ZoneMargin);
            y = rangeY.Clamp(y);
            y = AxisSmoothing.PixelSnap(y, tuning.PixelsPerUnit, rangeY);
            return new Point2(output.X, y);
        }

        // FollowRelativeSnap: 움직이는 축은 플레이어 그림 위치 기준 스냅(AxisSmoothing.FollowSnap)
        // 멈춘 축은 기존 격자 스냅이라 데드존 안에서 걸을 때 카메라 떨림 없음
        private Point2 FollowSnapped(Point2 output, Point2 previous, float deltaTime, Area? bounds, FollowTuning tuning,
            Vector3 target) {
            var s = Settings;
            if (!s.FollowRelativeSnap || tuning.PixelsPerUnit <= 0 || deltaTime <= 0f)
                return output;

            var anchor = SnapAnchor(target);
            var raw = _rig.Position;
            var minMove = s.FollowRelativeMinSpeed * deltaTime;
            var rangeX = bounds is { } bx ? AxisRange.ForCenter(bx.MinX, bx.MaxX, View.HalfWidth) : AxisRange.Unbounded;
            var rangeY = bounds is { } by ? AxisRange.ForCenter(by.MinY, by.MaxY, View.HalfHeight) : AxisRange.Unbounded;
            var x = Mathf.Abs(raw.X - previous.X) > minMove
                ? AxisSmoothing.FollowSnap(raw.X, anchor.x, tuning.PixelsPerUnit, rangeX)
                : output.X;
            var y = Mathf.Abs(raw.Y - previous.Y) > minMove
                ? AxisSmoothing.FollowSnap(raw.Y, anchor.y, tuning.PixelsPerUnit, rangeY)
                : output.Y;
            return new Point2(x, y);
        }

        // 추적 대상 아래 플레이어 그림(스냅 전 위치). 없으면 대상 위치
        private Vector3 SnapAnchor(Vector3 target) {
            var readout = MotionReadouts.Current;
            var visual = readout != null ? PlayerVisuals.For(readout.Body) : null;
            var follow = FollowTarget;
            if (visual == null || visual.Visual == null || follow == null)
                return target;
            var same = visual.Visual.IsChildOf(follow) || follow.IsChildOf(readout.Body.transform);
            return same ? visual.Visual.position : target;
        }

        public override void OnTargetObjectWarped(Transform target, Vector3 positionDelta) {
            base.OnTargetObjectWarped(target, positionDelta);
            if (target == FollowTarget)
                _snapRequested = true;
        }

        private Area? MapBounds() {
            if (_confiner == null)
                _confiner = GetComponent<CinemachineConfiner2D>();
            var shape = _confiner != null ? _confiner.BoundingShape2D : null;
            if (shape == null)
                return null;
            var b = shape.bounds;
            return new Area(b.min.x, b.min.y, b.max.x, b.max.y);
        }

        // 판정 못 읽으면 땅으로 간주(세로도 데드존 규칙만 적용)
        private bool IsGrounded() {
            var readout = MotionReadouts.Current;
            if (readout == null || readout.Body == null)
                return true;
            var body = readout.Body.transform;
            var follow = FollowTarget;
            var same = body == follow || follow.IsChildOf(body) || body.IsChildOf(follow);
            return !same || readout.IsGrounded;
        }
    }
}

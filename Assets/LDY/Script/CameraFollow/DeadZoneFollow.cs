using LDY.CameraFollow.Core;
using LDY.PlayerMotion;
using Unity.Cinemachine;
using UnityEngine;

namespace LDY.CameraFollow {
    // CinemachineFollow 대신 Body 단계에 붙는다. 경계는 같은 오브젝트의 CinemachineConfiner2D가 가리키는 Bounds를 쓴다.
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
                output = _rig.Step(player, IsGrounded(), deltaTime, View, bounds, tuning);
            }

            curState.RawPosition = new Vector3(output.X, output.Y, target.z + depth);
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

        // 플레이어 판정을 못 읽으면 땅에 있는 것으로 본다(세로도 데드존 규칙만 적용).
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

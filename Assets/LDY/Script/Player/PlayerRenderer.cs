using System.Collections.Generic;
using LDY.PlayerMotion;
using UnityEngine;
using UnityEngine.Rendering;

namespace LDY.Script {
    [DisallowMultipleComponent]
    public class PlayerRenderer : MonoBehaviour, IPlayerVisual {
        [SerializeField] private PlayerAnimSet animSet;
        [SerializeField] private SpriteRenderer target;
        [SerializeField] private PlayerAnimRules rules = new();
        [SerializeField] private bool resolveSourcesOnAwake = true;
        [SerializeField] private bool flipSprite = true;
        [Tooltip("그림만 1/PPU 격자에 맞춰 그린다(몸 위치는 그대로). 카메라 픽셀 스냅과 같은 격자라 1px 어긋남이 없어진다")]
        [SerializeField] private bool pixelSnap;

        private Vector3 _snapRestoreLocal;
        private bool _snapRestorePending;
        private IAltStatus _alt;
        private SpriteFlipDriver _flip;
        private PlayerAnimStateMachine _machine;
        private PoseSourceSet _pose;
        private SpriteFramePlayer _player;
        private bool _ready;
        private bool _landAvailable;

        private IPlayerMotionSource _source;

        public SpriteRenderer Target => target;

        public Transform Visual => target != null ? target.transform : null;

        public bool PixelSnap {
            get => pixelSnap;
            set => pixelSnap = value;
        }

        public Vector3 DrawnPosition {
            get {
                if (target == null)
                    return transform.position;
                var position = target.transform.position;
                return pixelSnap ? PlayerVisuals.Snap(position, SnapPixelsPerUnit) : position;
            }
        }

        private float SnapPixelsPerUnit => target != null && target.sprite != null ? target.sprite.pixelsPerUnit : 40f;

        private void OnEnable() {
            PlayerVisuals.Add(this);
            RenderPipelineManager.beginContextRendering += SnapBeforeRender;
            RenderPipelineManager.endContextRendering += RestoreAfterRender;
        }

        private void OnDisable() {
            PlayerVisuals.Remove(this);
            RenderPipelineManager.beginContextRendering -= SnapBeforeRender;
            RenderPipelineManager.endContextRendering -= RestoreAfterRender;
            RestoreAfterRender(default, null);
        }

        // 모든 LateUpdate(Cinemachine 카메라 스냅, PlayerGripRig의 그림 위치 갱신) 뒤, 그리기 직전에 맞춘다.
        // 그린 뒤에는 원래 localPosition으로 되돌려서 다음 프레임 계산이 스냅 값에 끌려가지 않게 한다.
        private void SnapBeforeRender(ScriptableRenderContext context, List<Camera> cameras) {
            if (!pixelSnap || target == null || _snapRestorePending)
                return;
            var visual = target.transform;
            _snapRestoreLocal = visual.localPosition;
            _snapRestorePending = true;
            visual.position = PlayerVisuals.Snap(visual.position, SnapPixelsPerUnit);
        }

        private void RestoreAfterRender(ScriptableRenderContext context, List<Camera> cameras) {
            if (!_snapRestorePending)
                return;
            _snapRestorePending = false;
            if (target != null)
                target.transform.localPosition = _snapRestoreLocal;
        }

        private void Awake() {
            if (resolveSourcesOnAwake)
                Initialize(GetComponent<IPlayerMotionSource>(), GetComponent<IAltStatus>(),
                    GetComponent<IGrabStateSource>(), GetComponent<IRowMoveSource>(), GetComponent<IRopeStateSource>(),
                    GetComponent<IBoxPoseSource>());
        }

        public void Initialize(IPlayerMotionSource source, IAltStatus alt, IGrabStateSource grab,
            IRowMoveSource rowMove, IRopeStateSource rope = null, IBoxPoseSource box = null) {
            if (target == null)
                target = GetComponentInChildren<SpriteRenderer>();

            _machine = new PlayerAnimStateMachine(rules);
            _player = new SpriteFramePlayer();
            _flip = new SpriteFlipDriver(target);

            switch (RendererReadinessRules.Evaluate(source != null, target != null, animSet != null)) {
                case RendererReadiness.Broken:
                    Debug.LogError("[PlayerRenderer] IPlayerMotionSource 또는 SpriteRenderer 없음, 비활성화", this);
                    enabled = false;
                    return;
                case RendererReadiness.MissingAnimSet:
                    Debug.LogWarning("[PlayerRenderer] PlayerAnimSet 없음, 기본 스프라이트를 유지합니다", this);
                    return;
            }

            _source = source;
            _alt = alt;
            _pose = new PoseSourceSet(grab, rowMove, rope, box);
            _ready = true;
            _landAvailable = animSet.Has(PlayerAnimId.Land);
            Play(_machine.Current, 0);
        }

        private void Update() {
            if (!_ready)
                return;

            if (_alt != null && _alt.Phase != AltPhase.Normal) {
                if (animSet.AltSprite != null)
                    target.sprite = animSet.AltSprite;
                return;
            }

            var dt = Time.deltaTime;
            var velocity = _source.Velocity;

            var input = new PlayerAnimInput(velocity, _source.IsGrounded, _source.IsInputLocked, dt,
                _player.Finished, _player.Frame, _pose.IsGrabbing, _pose.RowMove, _pose.IsRopeHanging,
                _landAvailable, boxPose: _pose.BoxPose);
            var id = _machine.Tick(input);
            if (_machine.Changed)
                Play(id, _machine.EntryFrame);

            _player.Tick(dt, PlaybackScale(id, velocity.x));
            ApplySprite();
            if (flipSprite)
                _flip.Apply(Facing(id), id == PlayerAnimId.Grab || RopePose.IsRope(id));
        }

        private int Facing(PlayerAnimId id) {
            var onBox = id == PlayerAnimId.Push || id == PlayerAnimId.Drag;
            return onBox && _pose.BoxSide != 0 ? _pose.BoxSide : _source.FacingSign;
        }

        private float PlaybackScale(PlayerAnimId id, float velocityX) {
            var scaled = id == PlayerAnimId.Walk || id == PlayerAnimId.Run;
            return scaled ? rules.SpeedScale(Mathf.Abs(velocityX)) : 1f;
        }

        private void Play(PlayerAnimId id, int startFrame) {
            _player.Play(animSet.Resolve(id), startFrame);
            ApplySprite();
        }

        private void ApplySprite() {
            var sprite = _player.Sprite;
            if (sprite != null)
                target.sprite = sprite;
        }
    }
}

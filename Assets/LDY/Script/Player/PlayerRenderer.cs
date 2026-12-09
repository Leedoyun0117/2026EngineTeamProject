using System.Collections.Generic;
using LDY.BoxMove.Core;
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
        private BoxMoveTracker _box;
        private BoxPoseProbe _probe;
        private BoxMoveDecision _boxLogged;
        private PlayerAnimId _idLogged;
        private bool _frozenLogged;
        private bool _boxFlipApplied;
        private bool _scaleFlipApplied;
        private bool _baseFlipX;
        private DragHoldReader _drag;
        private bool _rootTurnsByVelocity;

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

        // 모든 LateUpdate(Cinemachine 카메라 스냅, PlayerGripRig 그림 위치 갱신) 뒤, 그리기 직전에 스냅
        // 그린 뒤 원래 localPosition 복구. 다음 프레임 계산이 스냅 값에 끌려가는 것 방지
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
            _box = new BoxMoveTracker(rules.box);
            _probe = box as BoxPoseProbe;
            // 그림 자식(PinkVisual)에 붙을 수 있어서 루트(Rigidbody2D) 기준 탐색
            var body = GetComponentInParent<Rigidbody2D>();
            var root = body != null ? body.transform : transform;
            _drag = new DragHoldReader(root);
            // JJBPlayerRenderer가 있으면 루트가 속도 방향으로 Y 180 회전
            _rootTurnsByVelocity = root.GetComponentInChildren<JJB.Script.Player.JJBPlayerRenderer>(true) != null;
            _baseFlipX = target.flipX;
            _idLogged = _machine.Current;
            _ready = true;
            if (box == null)
                AnimDbg.Log("상자 센서(IBoxPoseSource) 없음: push/pull을 고를 수 없음", this);
            _landAvailable = animSet.Has(PlayerAnimId.Land);
            WarnMissingPushFrames();
            Play(_machine.Current, 0);
        }

        private static bool _pushFramesWarned;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetWarnings() => _pushFramesWarned = false;

        // Push 클립 null 프레임은 1회 경고만. 수정은 Cursor Relink 메뉴로 재생성
        private void WarnMissingPushFrames() {
            if (_pushFramesWarned || !animSet.Has(PlayerAnimId.Push))
                return;

            var clip = animSet.Resolve(PlayerAnimId.Push);
            var missing = new List<int>();
            for (var i = 0; i < clip.frames.Length; i++)
                if (clip.frames[i] == null)
                    missing.Add(i);
            if (missing.Count == 0)
                return;

            _pushFramesWarned = true;
            Debug.LogWarning($"[PlayerRenderer] {animSet.name}의 Push 클립 {clip.frames.Length}프레임 중 {missing.Count}개가 비어 있음"
                             + $"(프레임 {string.Join(", ", missing)}). 밀기 그림이 멈춰 보일 수 있음. "
                             + "LDY/Cursor Character/Relink After Overwrite로 다시 굽는다.", animSet);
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

            var grounded = _source.IsGrounded;
            var facts = _pose.BoxFacts.WithBody(grounded, _pose.IsRopeHanging);
            var box = _box.Step(facts, dt);

            var input = new PlayerAnimInput(velocity, grounded, _source.IsInputLocked, dt,
                _player.Finished, _player.Frame, _pose.IsGrabbing, _pose.RowMove, _pose.IsRopeHanging,
                _landAvailable, boxPose: BoxPoseRules.PoseFor(box.Kind), boxHoldPull: box.HoldPull);
            var id = _machine.Tick(input);
            if (_machine.Changed)
                Play(id, _machine.EntryFrame);

            // Grip이면 첫 프레임 정지
            if (!_machine.Frozen)
                _player.Tick(dt, PlaybackScale(id, velocity.x));
            ApplySprite();
            ApplyFacing(id, box);
            LogBoxChoice(facts, box, id);
        }

        // 상자 애니 중·드래그(DragSkill_HTY가 상자 잡음) 중엔 상자 쪽을 봄(당길 땐 뒷걸음)
        // JJBPlayer는 루트를 속도 방향으로 Y 180 회전, DragSkill_HTY는 잡을 때 루트 localScale.x를 상자 쪽 부호로 변경
        // 둘 다 감안해서 flipX 결정. 루트 회전은 실행 순서 무관하게 이번 프레임 값을 미리 계산
        // 상자 쪽 볼 일이 끝나면 원래 flipX 복구
        private void ApplyFacing(PlayerAnimId id, in BoxMoveDecision box) {
            var t = target.transform;
            var negativeScale = t.lossyScale.x < 0f;
            var pointsLeft = t.right.x < 0f;
            if (_rootTurnsByVelocity)
                pointsLeft = BoxMoveRules.RootPointsLeftAfterTurn(_source.Velocity.x, pointsLeft);

            // 드래그 중엔 애니·입력 무관하게 잡은 상자 쪽. 판정(BoxPoseProbe·BoxMoveTracker)은 그대로, 방향만
            var held = _drag != null ? _drag.HeldSide : 0;
            var side = held != 0 ? held : box.Active && box.Side != 0 && BoxPoseRules.IsBoxAnim(id) ? box.Side : 0;
            if (side != 0) {
                target.flipX = BoxMoveRules.FlipXToFace(side, BoxMoveRules.IsMirrored(pointsLeft, negativeScale));
                _boxFlipApplied = true;
                _scaleFlipApplied = false;
                return;
            }

            if (_boxFlipApplied) {
                target.flipX = _baseFlipX;
                _boxFlipApplied = false;
            }

            if (flipSprite) {
                _flip.Apply(BoxPoseRules.Facing(id, box.Side, _source.FacingSign),
                    id == PlayerAnimId.Grab || RopePose.IsRope(id));
                return;
            }

            // DragSkill_HTY가 놓을 때 바꾼 localScale.x를 안 되돌림
            // 음수가 남으면 이동 방향 반대로 보여서 flipX로 그 음수만 상쇄(로프·잡기 그림은 기존 유지)
            if (!_rootTurnsByVelocity || id == PlayerAnimId.Grab || RopePose.IsRope(id))
                return;
            if (negativeScale) {
                target.flipX = !_baseFlipX;
                _scaleFlipApplied = true;
            }
            else if (_scaleFlipApplied) {
                target.flipX = _baseFlipX;
                _scaleFlipApplied = false;
            }
        }

        private const float BoxLogInterval = 0.25f;
        private float _nextBoxLog;

        // 판정·클립 변경 시 + 상자에 붙어 있는 동안 0.25초마다 한 줄
        // 센서 사실(드래그/옆면/입력/땅) → 판정 → 클립, 실제 재생 클립(대체 여부, 빈 프레임 수), 센서 진단(overlap, 간격, 접촉)
        [System.Diagnostics.Conditional("UNITY_EDITOR"), System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        private void LogBoxChoice(in BoxMoveFacts facts, in BoxMoveDecision box, PlayerAnimId id) {
            if (!AnimDbg.Enabled)
                return;

            var changed = !box.SameAs(_boxLogged) || id != _idLogged || _machine.Frozen != _frozenLogged;
            var now = Time.unscaledTime;
            var near = facts.Dragging || facts.TouchSide != 0 || (_probe != null && _probe.NearBox);
            if (!changed && !(near && now >= _nextBoxLog))
                return;

            _nextBoxLog = now + BoxLogInterval;
            _boxLogged = box;
            _idLogged = id;
            _frozenLogged = _machine.Frozen;
            var inputSign = BoxMoveRules.InputSign(facts.InputX, rules.box.InputDeadZone);
            AnimDbg.Log($"{(changed ? "변경" : "유지")} | 드래그 {(facts.Dragging ? "O" : "X")}"
                        + (facts.Dragging ? $" 상자-플레이어 x {facts.DragOffsetX:0.00}" : $" 옆면 {facts.TouchSide}")
                        + $" [{_pose.BoxLabel}] 입력 {facts.InputX:0.00}(부호 {inputSign}) 땅 {(facts.Grounded ? "O" : "X")}"
                        + $" 로프 {(facts.OnRope ? "O" : "X")} 속도x {_source.Velocity.x:0.00} → {box} → 클립 {id}{(_machine.Frozen ? " (첫 프레임 정지)" : "")}"
                        + $" | {ClipInfo(id)}"
                        + (_probe != null ? " | " + _probe.Diagnose() : " | 센서 없음"),
                this);
        }

        // 클립 유무(없으면 대체), 프레임 수, null 프레임 수
        private string ClipInfo(PlayerAnimId id) {
            var clip = animSet.Resolve(id);
            if (clip == null || clip.frames == null)
                return $"재생 클립 없음({id})";

            var missing = 0;
            foreach (var frame in clip.frames)
                if (frame == null)
                    missing++;
            return $"{(animSet.Has(id) ? "세트 클립" : "대체 클립")} {clip.frames.Length}프레임 빈 {missing}";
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

using System.Collections.Generic;
using LDY.Hud.Core;
using LDY.StageFix.Core;
using UnityEngine;

namespace LDY.Hud {
    // 능력을 들고 있는 동안 그 능력으로 쓸 수 있는 화면 안 대상에 외곽선을, 지금 C로 쓰일 대상 하나에만 말풍선을 띄운다.
    // 말풍선이 다른 대상(쌓인 상자 등)과 겹치면 그 덩어리 맨 위로 올린다.
    // 능력이 바뀌면 그 프레임에 다시 찾고, 그 외에는 scanInterval마다 찾는다.
    public sealed class AbilityCuePresenter : MonoBehaviour, IHudPresenter, IHudTicker {
        [SerializeField] private HudSkin skin;
        [SerializeField] private HudKeyMap keyMap;
        [SerializeField] private CueBubblePool bubbles;

        private readonly CueTargetScanner _scanner = new CueTargetScanner();
        private readonly SkillRangeReader _range = new SkillRangeReader();
        private readonly CueOutlineSet _outlines = new CueOutlineSet();
        private readonly HtyHighlightSwitch _highlight = new HtyHighlightSwitch();
        private readonly StopCueController _stopCue = new StopCueController();
        private readonly CueRotationWatch _rotation = new CueRotationWatch();
        private readonly List<CueTarget> _targets = new List<CueTarget>();
        private readonly List<HudRect> _others = new List<HudRect>();
        private IAbilitySource _ability;
        private AbilitySlotState _held;
        private float _scanTimer;
        private Camera _camera;
        private int _longBubbleOwner;
        private Vector2 _longBubbleOffset;
        private float _longBubbleTime;

        public void Bind(HudPorts ports) {
            _ability = ports.Ability;
            _held = AbilitySlotState.Empty;
            _targets.Clear();
            HideAll();
        }

        public void Tick(float deltaTime) {
            var settings = AbilityCueSettings.Shared;
            _highlight.Apply(_range.Selector, settings.hideHtyHighlight);
            _stopCue.Tick(settings);

            var held = _ability?.Slot ?? AbilitySlotState.Empty;
            if (!AbilityCueRules.HasTargets(held)) {
                if (_held != held)
                    HideAll();
                _held = held;
                return;
            }

            var camera = WorldCamera();
            _scanTimer -= deltaTime;
            if (held != _held || _scanTimer <= 0f) {
                _held = held;
                _scanTimer = settings.scanInterval;
                _scanner.Scan(camera, held.Id, _targets);
                foreach (var target in _targets)
                    if (target.Alive)
                        _highlight.Remember(target.Sprite);
            }

            Present(settings, camera);
        }

        private void OnDisable() {
            HideAll();
            _highlight.Restore();
            _stopCue.Reset();
        }

        private void OnDestroy() => _stopCue.Dispose();

        private void Present(AbilityCueSettings settings, Camera camera) {
            var time = Time.unscaledTime;
            var brightness = CuePulse.Brightness(time, settings.blinkPeriod, settings.blinkMinBrightness);
            var height = settings.bubbleHeight + CuePulse.Bob(time, settings.bobPeriod, settings.bobAmplitude);
            var baseColor = settings.ColorOf(_held.Id);
            OutlineStyleRules.Strengthen(baseColor.r, baseColor.g, baseColor.b, settings.outlineStrength, out var sr, out var sg, out var sb);
            baseColor = new Color(sr, sg, sb, baseColor.a);
            var icon = Icon(_held.Id);
            var glyph = keyMap != null ? keyMap.Glyph(HudKey.UseSkill) : "C";
            var selected = _range.Selector != null ? _range.Selector._currentTarget : null;
            var view = camera != null ? CueTargetScanner.ViewRect(camera) : default;

            _range.Prepare(_held.Id);
            var active = ActiveTarget(selected);
            _outlines.BeginFrame();
            _others.Clear();
            var hasBubble = false;
            var bubbleRect = default(HudRect);
            var bubbleAlpha = 1f;
            var bubbleTarget = default(CueTarget);
            var bubbleRotating = false;
            foreach (var target in _targets) {
                if (!target.Alive || !target.Owner.gameObject.activeInHierarchy)
                    continue;

                var bounds = target.Collider.bounds;
                if (camera == null || !view.Overlaps(new Rect(bounds.min, bounds.size)))
                    continue;

                var rect = new HudRect(bounds.min.x, bounds.min.y, bounds.size.x, bounds.size.y);
                var rotating = _rotation.Observe(target.Owner.transform);
                var isActive = active != null && target.Owner.gameObject == active;
                var look = AbilityCueRules.Resolve(target.Ability, _held, _range.InRange(target.Owner.gameObject), isActive);
                if (!look.Visible) {
                    _others.Add(rect);
                    continue;
                }

                var alpha = look.Dimmed ? settings.outOfRangeAlpha : 1f;
                // 투명화 블록은 단색 복제(하얗게 보임) 대신 블록 자신의 점선 테두리로 알린다: 범위 안 옅게, 조준됨 진하게 깜빡임.
                if (target.Owner.TryGetComponent<OpacityObj_HTY>(out var opacityBlock)) {
                    opacityBlock.SetCue(OpacityCueRules.Resolve(!look.Dimmed, look.Thick));
                } else {
                    var level = CuePulse.For(look.Thick, brightness);
                    var color = new Color(baseColor.r * level, baseColor.g * level, baseColor.b * level, baseColor.a * alpha);
                    var width = OutlineStyleRules.Width(look.Thick, settings.outlineWidth, settings.selectedExtraWidth);
                    // 투명한 부모(콜라이더만 쓰는 벽 덩어리)는 자기 그림 대신 자식 블록마다 바깥선을 단다.
                    if (target.Parts != null) {
                        foreach (var part in target.Parts)
                            _outlines.Show(part, settings.outlineMaterial, color, width);
                    } else {
                        _outlines.Show(target.Sprite, settings.outlineMaterial, color, width);
                    }
                }

                // 말풍선은 지금 C로 실제 쓰일 대상 하나에만. 나머지는 외곽선만.
                if (look.ShowKey && !hasBubble) {
                    hasBubble = true;
                    bubbleRect = rect;
                    bubbleAlpha = alpha;
                    bubbleTarget = target;
                    bubbleRotating = rotating;
                } else {
                    _others.Add(rect);
                }
            }

            _outlines.EndFrame();
            var bubble = hasBubble && bubbles != null ? bubbles.Get(0) : null;
            if (bubble != null) {
                // 이미 멈춘 대상이면 C를 한 번 더 누르면 풀린다(StopObjSkill_HTY.UseSkill). 멈춤 테두리 장식 바깥에 놓는다.
                var stopped = _held.Id == AbilityId.Pause && _stopCue.IsStopped(bubbleTarget.Owner.gameObject);
                var ppu = bubbleTarget.Sprite != null && bubbleTarget.Sprite.sprite != null ? bubbleTarget.Sprite.sprite.pixelsPerUnit : 100f;
                var clearance = CueBubbleRules.RingClearance(stopped, settings.stopRingMargin, ppu, bubbleRotating);
                var targetRect = bubbleRect;
                bubbleRect = bubbleRotating
                    ? CueBubbleRules.AnchorAbovePivot(bubbleRect, bubbleTarget.Owner.transform.position.x,
                        bubbleTarget.Owner.transform.position.y, MaxReach(bubbleTarget) + clearance)
                    : CueBubbleRules.RaiseTop(bubbleRect, clearance);
                var hasExtent = bubble.WorldExtent(camera, height, out var halfWidth, out var reach);
                // 긴 대상: 가운데 대신 화면∩대상의 오른쪽 안쪽 x를 기준으로 쌓기 계산을 하고, 말풍선이 화면 위·아래 밖으로 나가지 않게 한다.
                var viewRect = new HudRect(view.x, view.y, view.width, view.height);
                var isLong = !bubbleRotating && camera != null && LongTargetAnchor.IsLong(targetRect, viewRect);
                if (isLong && LongTargetAnchor.TryOverlap(targetRect, viewRect, out var overlap)) {
                    var x = LongTargetAnchor.RightInsideX(overlap, LongTargetAnchor.Inset);
                    bubbleRect = new HudRect(x, bubbleRect.Y, 0f, bubbleRect.Height);
                } else {
                    isLong = false;
                }

                if (hasExtent)
                    bubbleRect = CueStack.Lift(bubbleRect, _others, halfWidth, reach);
                if (isLong)
                    bubbleRect = FollowLongAnchor(bubbleTarget.Owner.gameObject, bubbleRect, viewRect, hasExtent ? reach : 0f);
                else
                    _longBubbleOwner = 0;
                bubble.Show(camera, bubbleRect, icon, height, bubbleAlpha, glyph, CueBubbleRules.IconBrightness(stopped));
            } else {
                _longBubbleOwner = 0;
            }

            if (bubbles != null)
                bubbles.HideFrom(bubble != null ? 1 : 0);
        }

        // 긴 대상 말풍선 기준점(아래 가운데)을 화면 안으로 제한하고, 카메라 중심 기준 오프셋을 부드럽게 따라가게 한다(같은 대상인 동안).
        private HudRect FollowLongAnchor(GameObject owner, HudRect anchor, HudRect view, float reach) {
            var x = anchor.CenterX;
            var top = LongTargetAnchor.ClampBottom(anchor.Top, reach, view, LongTargetAnchor.VerticalMargin);
            var wantedX = x - view.CenterX;
            var wantedY = top - view.CenterY;
            var id = owner != null ? owner.GetInstanceID() : 0;
            var now = Time.unscaledTime;
            if (id == 0 || id != _longBubbleOwner) {
                _longBubbleOwner = id;
                _longBubbleOffset = new Vector2(wantedX, wantedY);
            } else {
                var dt = Mathf.Max(0f, now - _longBubbleTime);
                _longBubbleOffset = new Vector2(
                    LongTargetAnchor.Follow(_longBubbleOffset.x, wantedX, dt, LongTargetAnchor.FollowRate),
                    LongTargetAnchor.Follow(_longBubbleOffset.y, wantedY, dt, LongTargetAnchor.FollowRate));
            }

            _longBubbleTime = now;
            // 말풍선 배치는 CenterX·Top만 읽는다.
            return new HudRect(view.CenterX + _longBubbleOffset.x, view.CenterY + _longBubbleOffset.y, 0f, 0f);
        }

        private static readonly float[] CornerBuffer = new float[8];

        // 대상이 자기 위치(회전축)를 중심으로 돌 때 닿는 최대 반경. 스프라이트 로컬 경계 모서리의 월드 위치까지 거리라
        // 비균일 스케일이 있어도, 어떤 각도에서도 같은 값이다. 스프라이트가 없으면 콜라이더 경계의 반대각선 절반.
        private static float MaxReach(CueTarget target) {
            var pivot = target.Owner.transform.position;
            var sprite = target.Sprite;
            if (sprite == null || sprite.sprite == null)
                return target.Collider.bounds.extents.magnitude;

            var local = sprite.localBounds;
            var min = local.min;
            var max = local.max;
            var t = sprite.transform;
            var corner = 0;
            for (var i = 0; i < 4; i++) {
                var world = t.TransformPoint(new Vector3((i & 1) == 0 ? min.x : max.x, (i & 2) == 0 ? min.y : max.y, 0f));
                CornerBuffer[corner++] = world.x;
                CornerBuffer[corner++] = world.y;
            }

            return CueBubbleRules.MaxReach(pivot.x, pivot.y, CornerBuffer);
        }

        // 지금 C를 누르면 실제로 잡히거나 쓰일 대상. 드래그는 DragSkill_HTY와 같은 기준(잡고 있으면 그것, 아니면 겹친 것 중 첫 DragObj),
        // 나머지는 TargetSelector_HTY가 고른 대상.
        private GameObject ActiveTarget(Transform selected) {
            if (_held.Id == AbilityId.Drag)
                return _range.DragPick();
            return selected != null ? selected.gameObject : null;
        }

        private Sprite Icon(AbilityId id) {
            var entry = skin != null ? skin.Find(id) : null;
            return entry != null && entry.icon != null ? entry.icon : skin != null ? skin.emptyIcon : null;
        }

        private void HideAll() {
            _outlines.HideAll();
            if (bubbles != null)
                bubbles.HideFrom(0);
        }

        private Camera WorldCamera() {
            if (_camera == null || !_camera.isActiveAndEnabled)
                _camera = Camera.main;
            return _camera;
        }
    }
}

using System.Collections.Generic;
using LDY.Hud.Core;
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
        private readonly List<CueTarget> _targets = new List<CueTarget>();
        private readonly List<HudRect> _others = new List<HudRect>();
        private IAbilitySource _ability;
        private AbilitySlotState _held;
        private float _scanTimer;
        private Camera _camera;

        public void Bind(HudPorts ports) {
            _ability = ports.Ability;
            _held = AbilitySlotState.Empty;
            _targets.Clear();
            HideAll();
        }

        public void Tick(float deltaTime) {
            var settings = AbilityCueSettings.Shared;
            _highlight.Apply(_range.Selector, settings.hideHtyHighlight);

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
            }

            Present(settings, camera);
        }

        private void OnDisable() {
            HideAll();
            _highlight.Restore();
        }

        private void Present(AbilityCueSettings settings, Camera camera) {
            var time = Time.unscaledTime;
            var brightness = CuePulse.Brightness(time, settings.blinkPeriod, settings.blinkMinBrightness);
            var height = settings.bubbleHeight + CuePulse.Bob(time, settings.bobPeriod, settings.bobAmplitude);
            var baseColor = settings.ColorOf(_held.Id);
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
            foreach (var target in _targets) {
                if (!target.Alive || !target.Owner.gameObject.activeInHierarchy)
                    continue;

                var bounds = target.Collider.bounds;
                if (camera == null || !view.Overlaps(new Rect(bounds.min, bounds.size)))
                    continue;

                var rect = new HudRect(bounds.min.x, bounds.min.y, bounds.size.x, bounds.size.y);
                var isActive = active != null && target.Owner.gameObject == active;
                var look = AbilityCueRules.Resolve(target.Ability, _held, _range.InRange(target.Owner.gameObject), isActive);
                if (!look.Visible) {
                    _others.Add(rect);
                    continue;
                }

                var alpha = look.Dimmed ? settings.outOfRangeAlpha : 1f;
                var color = new Color(baseColor.r * brightness, baseColor.g * brightness, baseColor.b * brightness, baseColor.a * alpha);
                _outlines.Show(target.Sprite, settings.outlineMaterial, color, look.Thick);

                // 말풍선은 지금 C로 실제 쓰일 대상 하나에만. 나머지는 외곽선만.
                if (look.ShowKey && !hasBubble) {
                    hasBubble = true;
                    bubbleRect = rect;
                    bubbleAlpha = alpha;
                } else {
                    _others.Add(rect);
                }
            }

            _outlines.EndFrame();
            var bubble = hasBubble && bubbles != null ? bubbles.Get(0) : null;
            if (bubble != null) {
                if (bubble.WorldExtent(camera, height, out var halfWidth, out var reach))
                    bubbleRect = CueStack.Lift(bubbleRect, _others, halfWidth, reach);
                bubble.Show(camera, bubbleRect, icon, height, bubbleAlpha, glyph);
            }

            if (bubbles != null)
                bubbles.HideFrom(bubble != null ? 1 : 0);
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

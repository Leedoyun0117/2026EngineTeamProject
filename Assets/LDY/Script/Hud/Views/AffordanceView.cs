using System;
using LDY.Hud.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LDY.Hud {
    [Serializable]
    public sealed class AffordanceBadge {
        public AbilityId id;
        public Image icon;
    }

    // 대상 오브젝트의 bounds에 맞춰 붙는 표시 묶음. 부모(대상)의 스케일·회전이 표시에 번지지 않도록 매번 상쇄한다.
    // 캔버스 1픽셀 = 월드 1/pixelsPerUnit. 켜져 있을 때만 갱신한다.
    public sealed class AffordanceView : MonoBehaviour {
        [SerializeField] private RectTransform outline;
        [SerializeField] private RectTransform badgeRoot;
        [SerializeField] private AffordanceBadge[] badges = Array.Empty<AffordanceBadge>();
        [SerializeField] private RectTransform keyCap;
        [SerializeField] private TMP_Text keyGlyph;
        [SerializeField] private HudKeyMap keyMap;
        [SerializeField] [Min(1f)] private float pixelsPerUnit = 40f;
        [SerializeField] [Min(0)] private int outlinePadding = 2;
        [SerializeField] [Min(0)] private int badgeGap = 2;
        [SerializeField] [Range(0f, 1f)] private float weakAlpha = 0.45f;

        private Transform _target;
        private AffordanceState _state;
        private bool _visible;

        public void Bind(Transform target) => _target = target;

        public void Show(AffordanceState state) {
            _state = state;
            Apply();
            SetVisible(!state.IsEmpty);
            if (_visible)
                Place();
        }

        private void LateUpdate() {
            if (_visible)
                Place();
        }

        private void SetVisible(bool visible) {
            _visible = visible;
            var canvas = GetComponent<Canvas>();
            if (canvas != null && canvas.enabled != visible)
                canvas.enabled = visible;
        }

        private void Apply() {
            if (outline != null)
                outline.gameObject.SetActive(_state.Outline);

            if (keyCap != null) {
                keyCap.gameObject.SetActive(_state.AbsorbKey);
                if (_state.AbsorbKey && keyGlyph != null)
                    keyGlyph.text = keyMap != null ? keyMap.Glyph(HudKey.Absorb) : "E";
            }

            var showBadge = false;
            foreach (var badge in badges) {
                if (badge?.icon == null)
                    continue;

                var on = _state.HasBadge && badge.id == _state.Badge;
                badge.icon.gameObject.SetActive(on);
                if (!on)
                    continue;

                showBadge = true;
                var color = badge.icon.color;
                color.a = _state.BadgeStrong ? 1f : weakAlpha;
                badge.icon.color = color;
            }

            if (badgeRoot != null)
                badgeRoot.gameObject.SetActive(showBadge);
        }

        private void Place() {
            if (_target == null)
                return;

            var bounds = BoundsOf(_target.gameObject);
            var pixel = 1f / pixelsPerUnit;
            var scale = Vector3.one * pixel;
            var parent = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
            transform.localScale = new Vector3(Safe(scale.x, parent.x), Safe(scale.y, parent.y), 1f);
            transform.rotation = Quaternion.identity;
            transform.position = new Vector3(PixelSnap.Snap(bounds.center.x, pixel), PixelSnap.Snap(bounds.center.y, pixel),
                _target.position.z);

            var width = PixelSnap.Snap(bounds.size.x * pixelsPerUnit);
            var height = PixelSnap.Snap(bounds.size.y * pixelsPerUnit);
            var rect = (RectTransform)transform;
            rect.sizeDelta = new Vector2(width, height);

            if (outline != null)
                outline.sizeDelta = new Vector2(width + outlinePadding * 2, height + outlinePadding * 2);

            var topY = height * 0.5f + outlinePadding + badgeGap;
            if (badgeRoot != null)
                badgeRoot.anchoredPosition = new Vector2(0f, topY);
            if (keyCap != null)
                keyCap.anchoredPosition = new Vector2(0f, topY + (badgeRoot != null && badgeRoot.gameObject.activeSelf ? badgeRoot.sizeDelta.y + badgeGap : 0f));
        }

        private static float Safe(float wanted, float parentScale) =>
            Mathf.Abs(parentScale) < 0.0001f ? wanted : wanted / Mathf.Abs(parentScale);

        private static Bounds BoundsOf(GameObject target) {
            if (target.TryGetComponent<Collider2D>(out var own) && own.enabled)
                return own.bounds;

            var child = target.GetComponentInChildren<Collider2D>();
            if (child != null)
                return child.bounds;

            var renderer = target.GetComponentInChildren<Renderer>();
            return renderer != null ? renderer.bounds : new Bounds(target.transform.position, Vector3.one);
        }
    }
}

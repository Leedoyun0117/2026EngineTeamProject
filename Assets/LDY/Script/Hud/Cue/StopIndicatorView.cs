using System.Collections.Generic;
using LDY.Hud.Core;
using UnityEngine;

namespace LDY.Hud {
    // 멈춘(StopObjSkill_HTY) 오브젝트를 감싸는 실선 네 모서리 꺾쇠 + 오른쪽 위 "||" 아이콘.
    // 투명화의 점선 테두리(OpacityOutline)와 헷갈리지 않게 실선으로 그린다. StopCueController가 멈춤/풀림 때 만들고 Tick을 부른다.
    // 멈춘 순간의 월드 경계로 한 번 배치하고(대상의 자식이 아니라 따로 둠) 멈춘 동안은 움직이지 않는다. 풀리면 0.15초 동안 사라진다.
    // 긴 대상(화면 폭의 40% 초과, LongTargetAnchor)은 "||"만 화면과 대상이 겹친 영역의 오른쪽 안쪽으로 옮겨 카메라를 부드럽게 따라가고,
    // 대상이 완전히 화면 밖이면 "||"를 숨긴다. 꺾쇠는 항상 대상 경계 그대로.
    internal sealed class StopIndicatorView : MonoBehaviour {
        public const int Order = 482; // 바깥선(480)·대상 재그리기(481) 위
        private const float Thickness = 1f / 40f; // 1px (PPU 40)
        private const float ArmLength = 0.3f;
        private const float Gap = 0.1f;
        private const float FadeSeconds = 0.15f;
        private const float BarHeight = 0.2f;
        private const float BarWidth = 2f / 40f;
        private const float BarGap = 2f / 40f;

        private static readonly Color BracketColor = Color.white;
        private static readonly Color IconColor = new Color(0x9F / 255f, 0xE8 / 255f, 0xFF / 255f, 1f);
        private static readonly List<SpriteRenderer> Buffer = new List<SpriteRenderer>();
        private static Sprite _pixel;

        private readonly List<SpriteRenderer> _parts = new List<SpriteRenderer>();
        private readonly List<Color> _colors = new List<Color>();
        private GameObject _target;
        private float _releaseTime = -1f;
        private Bounds _bounds;
        private Transform _icon;
        private Vector2 _iconHome;     // 작은 대상일 때 "||" 오른쪽 아래 모서리(원래 자리)
        private Vector2 _iconOffset;   // 긴 대상일 때 카메라 중심 기준 현재 오프셋(부드럽게 따라감)
        private bool _iconFollowing;
        private float _lastTick = -1f;
        private Camera _camera;

        private static float IconWidth => BarWidth * 2f + BarGap;

        // 그릴 경계가 없으면(보이는 렌더러가 하나도 없으면) null.
        public static StopIndicatorView Create(GameObject target, Material material, Transform root) {
            if (target == null || material == null || !TryBounds(target, out var bounds, out var layer))
                return null;

            var go = new GameObject("LDY_StopIndicator") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(root, false);
            var view = go.AddComponent<StopIndicatorView>();
            view._target = target;
            view.Build(bounds, material, layer);
            return view;
        }

        public void Release(float now) {
            if (_releaseTime < 0f)
                _releaseTime = now;
        }

        // false면 끝난 것(호출 쪽이 파괴한다).
        public bool Tick(float now) {
            if (_target == null)
                return false;

            UpdateIcon(now);
            var alpha = 1f;
            if (_releaseTime >= 0f) {
                alpha = 1f - Mathf.Clamp01((now - _releaseTime) / FadeSeconds);
                if (alpha <= 0f)
                    return false;
            }

            for (var i = 0; i < _parts.Count; i++) {
                var c = _colors[i];
                _parts[i].color = new Color(c.r, c.g, c.b, c.a * alpha);
            }

            return true;
        }

        // 작은 대상: 원래 자리(경계 오른쪽 위) 고정. 긴 대상: 화면∩대상의 오른쪽 끝에서 안쪽, 화면 위아래 여백 안. 카메라 기준 오프셋을 부드럽게 따라간다.
        private void UpdateIcon(float now) {
            if (_icon == null)
                return;

            var dt = _lastTick < 0f ? 0f : Mathf.Max(0f, now - _lastTick);
            _lastTick = now;
            var camera = WorldCamera();
            var target = new HudRect(_bounds.min.x, _bounds.min.y, _bounds.size.x, _bounds.size.y);
            if (camera == null || !camera.orthographic) {
                PlaceIconHome();
                return;
            }

            var rect = CueTargetScanner.ViewRect(camera);
            var view = new HudRect(rect.x, rect.y, rect.width, rect.height);
            if (!LongTargetAnchor.IsLong(target, view)) {
                PlaceIconHome();
                return;
            }

            if (!LongTargetAnchor.TryOverlap(target, view, out var overlap)) {
                _iconFollowing = false;
                if (_icon.gameObject.activeSelf)
                    _icon.gameObject.SetActive(false);
                return;
            }

            // 오른쪽 끝(아이콘 오른쪽 모서리) x, 아래 y. 원래 높이(대상 윗변 위)를 화면 안으로 제한한다.
            var right = LongTargetAnchor.RightInsideX(overlap, LongTargetAnchor.Inset);
            var bottom = LongTargetAnchor.ClampBottom(_iconHome.y, BarHeight, view, LongTargetAnchor.VerticalMargin);
            var center = new Vector2(view.CenterX, view.CenterY);
            var wanted = new Vector2(right, bottom) - center;
            if (!_iconFollowing) {
                _iconOffset = wanted;
                _iconFollowing = true;
            } else {
                _iconOffset = new Vector2(
                    LongTargetAnchor.Follow(_iconOffset.x, wanted.x, dt, LongTargetAnchor.FollowRate),
                    LongTargetAnchor.Follow(_iconOffset.y, wanted.y, dt, LongTargetAnchor.FollowRate));
            }

            var p = center + _iconOffset;
            _icon.position = new Vector3(p.x, p.y, 0f);
            if (!_icon.gameObject.activeSelf)
                _icon.gameObject.SetActive(true);
        }

        private void PlaceIconHome() {
            _iconFollowing = false;
            _icon.position = new Vector3(_iconHome.x, _iconHome.y, 0f);
            if (!_icon.gameObject.activeSelf)
                _icon.gameObject.SetActive(true);
        }

        private Camera WorldCamera() {
            if (_camera == null || !_camera.isActiveAndEnabled)
                _camera = Camera.main;
            return _camera;
        }

        // 대상 자신과 자식 중 실제로 보이는 렌더러(SpriteOutline.IsDrawn)의 월드 경계. 우리 표시용(DontSave) 렌더러는 뺀다.
        private static bool TryBounds(GameObject target, out Bounds bounds, out int layer) {
            bounds = default;
            layer = 0;
            var found = false;
            Buffer.Clear();
            target.GetComponentsInChildren(false, Buffer);
            foreach (var sr in Buffer) {
                if ((sr.hideFlags & HideFlags.DontSave) != 0 || !SpriteOutline.IsDrawn(sr))
                    continue;

                if (!found) {
                    bounds = sr.bounds;
                    layer = sr.sortingLayerID;
                    found = true;
                } else {
                    bounds.Encapsulate(sr.bounds);
                }
            }

            Buffer.Clear();
            return found;
        }

        private void Build(Bounds bounds, Material material, int layer) {
            var minX = bounds.min.x - Gap;
            var minY = bounds.min.y - Gap;
            var maxX = bounds.max.x + Gap;
            var maxY = bounds.max.y + Gap;
            var arm = Mathf.Min(ArmLength, (maxX - minX) * 0.5f, (maxY - minY) * 0.5f);
            var t = Thickness;

            // 모서리마다 가로·세로 한 줄씩. 선은 경계 바깥쪽으로 두께만큼 놓는다.
            Corner(minX, minY, 1f, 1f, arm, t, material, layer);
            Corner(maxX, minY, -1f, 1f, arm, t, material, layer);
            Corner(minX, maxY, 1f, -1f, arm, t, material, layer);
            Corner(maxX, maxY, -1f, -1f, arm, t, material, layer);

            // "||": 오른쪽 위 꺾쇠 바로 위, 오른쪽 끝 맞춤. 긴 대상이면 UpdateIcon이 묶음(Icon)만 옮긴다.
            _bounds = bounds;
            _iconHome = new Vector2(maxX + t, maxY + t + BarGap);
            var icon = new GameObject("Icon") { hideFlags = HideFlags.DontSave };
            icon.transform.SetParent(transform, false);
            icon.transform.position = new Vector3(_iconHome.x, _iconHome.y, 0f);
            _icon = icon.transform;
            AddBar(-BarWidth, 0f, BarWidth, BarHeight, IconColor, material, layer, _icon);
            AddBar(-IconWidth, 0f, BarWidth, BarHeight, IconColor, material, layer, _icon);
        }

        // (x, y) 모서리에서 dx, dy 방향(안쪽)으로 팔을 뻗는다.
        private void Corner(float x, float y, float dx, float dy, float arm, float t, Material material, int layer) {
            var ox = dx > 0f ? x - t : x;      // 세로선의 x 시작(바깥쪽으로 t)
            var oy = dy > 0f ? y - t : y;      // 가로선의 y 시작
            var hx = dx > 0f ? x - t : x - arm; // 가로선 x 시작(모서리 칸 포함)
            var vy = dy > 0f ? y - t : y - arm; // 세로선 y 시작
            AddBar(hx, oy, arm + t, t, BracketColor, material, layer);
            AddBar(ox, vy, t, arm + t, BracketColor, material, layer);
        }

        // parent가 있으면 (x, y)는 그 묶음 기준 로컬 좌표, 없으면 월드 좌표.
        private void AddBar(float x, float y, float width, float height, Color color, Material material, int layer, Transform parent = null) {
            var go = new GameObject("Seg") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(parent != null ? parent : transform, false);
            var center = new Vector3(x + width * 0.5f, y + height * 0.5f, 0f);
            if (parent != null)
                go.transform.localPosition = center;
            else
                go.transform.position = center;
            go.transform.localScale = new Vector3(width, height, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Pixel();
            sr.sharedMaterial = material;
            sr.sortingLayerID = layer;
            sr.sortingOrder = Order;
            sr.color = color;
            _parts.Add(sr);
            _colors.Add(color);
        }

        // 1유닛 크기 흰 픽셀(중심 피벗). 스케일로 선 크기를 정한다.
        private static Sprite Pixel() {
            if (_pixel != null)
                return _pixel;

            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false) {
                filterMode = FilterMode.Point,
                hideFlags = HideFlags.DontSave,
                name = "LDY_StopIndicatorPixel"
            };
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            _pixel = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
            _pixel.hideFlags = HideFlags.DontSave;
            _pixel.name = "LDY_StopIndicatorPixel";
            return _pixel;
        }
    }
}

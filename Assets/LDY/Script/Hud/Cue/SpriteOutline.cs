using System.Collections.Generic;
using LDY.Hud.Core;
using UnityEngine;

namespace LDY.Hud {
    // 단색 복제를 1px(또는 2px)씩 밀어 뒤에 깔아 바깥선 생성. 대상 머티리얼은 손대면 안 됨
    // (TargetSelector_HTY가 대상 머티리얼을 갈아 끼우기 때문). 오프셋은 1/PPU 단위라 픽셀 격자에 맞음
    public sealed class SpriteOutline : MonoBehaviour {
        private readonly List<SpriteRenderer> _copies = new List<SpriteRenderer>();
        private SpriteRenderer _source;
        private SpriteRenderer _fill;
        private Material _material;
        private IReadOnlyList<PixelCell> _offsets = OutlineStyleRules.Offsets(1);
        private Color _color;
        private bool _shown;

        public static SpriteOutline Attach(SpriteRenderer source, Material material) {
            var go = new GameObject("LDY_AbilityOutline") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(source.transform, false);
            var outline = go.AddComponent<SpriteOutline>();
            outline._source = source;
            outline._material = material;
            return outline;
        }

        public void Show(Color color, int width) {
            _color = color;
            _offsets = OutlineStyleRules.Offsets(width);
            _shown = true;
            Sync();
        }

        public void Hide() {
            if (!_shown)
                return;

            _shown = false;
            foreach (var copy in _copies)
                if (copy != null)
                    copy.enabled = false;
            if (_fill != null)
                _fill.enabled = false;
        }

        private void LateUpdate() {
            if (_shown)
                Sync();
        }

        private void Sync() {
            if (_source == null || _material == null)
                return;

            // 원본이 꺼졌거나 알파≈0(콜라이더만 쓰는 투명 부모 등)이면 바깥선·재그리기 둘 다 생략
            var visible = IsDrawn(_source);
            while (_copies.Count < _offsets.Count)
                _copies.Add(CreateCopy(_copies.Count));

            var pixel = visible ? 1f / _source.sprite.pixelsPerUnit : 0f;
            SyncFill(visible);
            for (var i = 0; i < _copies.Count; i++) {
                var copy = _copies[i];
                var on = visible && i < _offsets.Count;
                copy.enabled = on;
                if (!on)
                    continue;

                CopyLook(copy);
                var world = new Vector3(_offsets[i].X * pixel, _offsets[i].Y * pixel, 0f);
                copy.transform.localPosition = _source.transform.InverseTransformVector(world);
            }
        }

        private void CopyLook(SpriteRenderer copy) {
            copy.sprite = _source.sprite;
            copy.flipX = _source.flipX;
            copy.flipY = _source.flipY;
            copy.drawMode = _source.drawMode;
            if (_source.drawMode != SpriteDrawMode.Simple)
                copy.size = _source.size;
            copy.sortingLayerID = _source.sortingLayerID;
            copy.sortingOrder = EdgeOrder;
            copy.color = new Color(_color.r, _color.g, _color.b, _color.a * _source.color.a);
        }

        // 이 미만이면 안 보이는 렌더러로 간주
        public const float HiddenAlpha = 0.01f;

        // 켜짐 + 활성 + 스프라이트 있음 + 알파가 보일 만큼
        public static bool IsDrawn(SpriteRenderer renderer) =>
            renderer != null && renderer.enabled && renderer.gameObject.activeInHierarchy &&
            renderer.sprite != null && renderer.color.a >= HiddenAlpha;

        // 월드 오브젝트보다 항상 앞, 화면 UI(월드 캔버스 590~600, Overlay)보다는 뒤
        // 바깥선(EdgeOrder) 위에 대상 모습(FillOrder)을 한 번 더 그려 단색으로 덮이지 않게. 다른 오브젝트 정렬값은 그대로
        public const int EdgeOrder = 480;
        public const int FillOrder = 481;

        private void SyncFill(bool visible) {
            if (_fill == null) {
                var go = new GameObject("Fill") { hideFlags = HideFlags.DontSave };
                go.transform.SetParent(transform, false);
                _fill = go.AddComponent<SpriteRenderer>();
            }

            _fill.enabled = visible;
            if (!visible)
                return;

            _fill.sprite = _source.sprite;
            _fill.flipX = _source.flipX;
            _fill.flipY = _source.flipY;
            _fill.drawMode = _source.drawMode;
            if (_source.drawMode != SpriteDrawMode.Simple)
                _fill.size = _source.size;
            _fill.sharedMaterial = _source.sharedMaterial;
            _fill.color = _source.color;
            _fill.sortingLayerID = _source.sortingLayerID;
            _fill.sortingOrder = FillOrder;
            _fill.transform.localPosition = Vector3.zero;
        }

        private SpriteRenderer CreateCopy(int index) {
            var go = new GameObject("Edge " + index) { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(transform, false);
            var copy = go.AddComponent<SpriteRenderer>();
            copy.sharedMaterial = _material;
            copy.enabled = false;
            return copy;
        }
    }
}

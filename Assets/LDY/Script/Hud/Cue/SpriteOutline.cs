using System.Collections.Generic;
using LDY.Hud.Core;
using UnityEngine;

namespace LDY.Hud {
    // 대상 스프라이트의 단색 복제를 1px(또는 2px)씩 밀어 뒤에 깔아 바깥선을 만든다. 대상의 머티리얼은 건드리지 않는다
    // (TargetSelector_HTY가 대상 머티리얼을 갈아 끼우므로). 오프셋은 스프라이트 픽셀(1/PPU) 단위라 선이 픽셀 격자에 놓인다.
    public sealed class SpriteOutline : MonoBehaviour {
        private readonly List<SpriteRenderer> _copies = new List<SpriteRenderer>();
        private SpriteRenderer _source;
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
        }

        private void LateUpdate() {
            if (_shown)
                Sync();
        }

        private void Sync() {
            if (_source == null || _material == null)
                return;

            var visible = _source.enabled && _source.gameObject.activeInHierarchy && _source.sprite != null;
            while (_copies.Count < _offsets.Count)
                _copies.Add(CreateCopy(_copies.Count));

            var pixel = visible ? 1f / _source.sprite.pixelsPerUnit : 0f;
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
            copy.sortingOrder = _source.sortingOrder - 1;
            copy.color = _color;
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

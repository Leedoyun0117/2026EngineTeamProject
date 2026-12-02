using System.Collections.Generic;
using UnityEngine;

namespace LDY.Hud {
    // 대상 스프라이트마다 SpriteOutline을 하나씩 붙여 두고, 이번 프레임에 쓰지 않은 것은 숨긴다.
    public sealed class CueOutlineSet {
        private readonly Dictionary<SpriteRenderer, SpriteOutline> _outlines = new Dictionary<SpriteRenderer, SpriteOutline>();
        private readonly HashSet<SpriteRenderer> _used = new HashSet<SpriteRenderer>();
        private readonly List<SpriteRenderer> _dead = new List<SpriteRenderer>();

        public void BeginFrame() => _used.Clear();

        public void Show(SpriteRenderer sprite, Material material, Color color, bool thick) {
            if (sprite == null || material == null)
                return;

            if (!_outlines.TryGetValue(sprite, out var outline) || outline == null) {
                outline = SpriteOutline.Attach(sprite, material);
                _outlines[sprite] = outline;
            }

            _used.Add(sprite);
            outline.Show(color, thick);
        }

        public void EndFrame() {
            _dead.Clear();
            foreach (var pair in _outlines) {
                if (pair.Key == null || pair.Value == null) {
                    _dead.Add(pair.Key);
                    continue;
                }

                if (!_used.Contains(pair.Key))
                    pair.Value.Hide();
            }

            foreach (var key in _dead)
                _outlines.Remove(key);
        }

        public void HideAll() {
            BeginFrame();
            EndFrame();
        }
    }
}

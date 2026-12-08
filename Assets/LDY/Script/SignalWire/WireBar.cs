using UnityEngine;

namespace LDY.SignalWire {
    // 좌표가 전부 정수 픽셀이라 격자에 맞음
    internal sealed class WireBar {
        private readonly SpriteRenderer _sr;
        private readonly int _ppu;

        public WireBar(Transform parent, string name, WireSprites sprites, int ppu, int layerId, int order) {
            _ppu = ppu;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            _sr = go.AddComponent<SpriteRenderer>();
            _sr.sprite = sprites.Pixel;
            _sr.sortingLayerID = layerId;
            _sr.sortingOrder = order;
            _sr.enabled = false;
        }

        public Color Color {
            set => _sr.color = value;
        }

        public void Set(int x0, int y0, int w, int h) {
            if (w <= 0 || h <= 0) {
                _sr.enabled = false;
                return;
            }

            _sr.enabled = true;
            var t = _sr.transform;
            t.position = new Vector3((x0 + w * 0.5f) / _ppu, (y0 + h * 0.5f) / _ppu, 0f);
            t.localScale = new Vector3(w, h, 1f);
        }

        public void Hide() => _sr.enabled = false;
    }

    // 지형 속이면 "새긴 홈"(어두운 홈 + 아래·오른쪽 밝은 테두리),
    // 공중이면 어두운 외곽선 실선 케이블. 켜짐은 소스 색이 앞쪽 끝이 가장 밝게 차오르며 덮음
    internal sealed class LineVisual {
        private readonly bool _horizontal;
        private readonly bool _air;
        private readonly int _x0, _y0, _w, _h;
        private readonly WireBar _base, _edge;
        private readonly WireBar _glow, _body, _core, _head;

        // x0,y0,w,h: 선 전체 픽셀 사각형. groundOrder/airOrder: 기준 정렬값
        public LineVisual(Transform parent, WireSprites sprites, int ppu, int layerId, bool air, bool horizontal,
            int x0, int y0, int w, int h, int order, Color terrain, WireVisuals visuals) {
            _air = air;
            _horizontal = horizontal;
            _x0 = x0;
            _y0 = y0;
            _w = w;
            _h = h;

            if (air) {
                _base = new WireBar(parent, "CableOutline", sprites, ppu, layerId, order);
                _base.Color = visuals.Outline;
                _base.Set(x0 - 1, y0 - 1, w + 2, h + 2);
                _body = new WireBar(parent, "Cable", sprites, ppu, layerId, order + 1);
                _body.Color = visuals.Cable;
                _body.Set(x0, y0, w, h);
                _glow = null;
                _core = null;
                _edge = null;
                _lit = new WireBar(parent, "CableLit", sprites, ppu, layerId, order + 2);
                _head = new WireBar(parent, "CableHead", sprites, ppu, layerId, order + 3);
            }
            else {
                _base = new WireBar(parent, "Groove", sprites, ppu, layerId, order);
                _base.Color = WireVisuals.Groove(terrain);
                _base.Set(x0, y0, w, h);
                _edge = new WireBar(parent, "GrooveEdge", sprites, ppu, layerId, order);
                _edge.Color = WireVisuals.Edge(terrain);
                if (horizontal) _edge.Set(x0, y0 - 1, w, 1);
                else _edge.Set(x0 + w, y0, 1, h);
                _glow = new WireBar(parent, "Glow", sprites, ppu, layerId, order + 1);
                _lit = new WireBar(parent, "Lit", sprites, ppu, layerId, order + 2);
                _core = new WireBar(parent, "Core", sprites, ppu, layerId, order + 3);
                _head = new WireBar(parent, "Head", sprites, ppu, layerId, order + 4);
            }
        }

        private readonly WireBar _lit;

        // f: 찬 비율(0..1), anchorLow: 왼쪽/아래부터 차는지, lit: 소스 색, pulse: 앞쪽 끝 색
        public void SetFill(float f, bool anchorLow, Color lit, Color pulse) {
            if (f <= 0f) {
                _lit.Hide();
                _head.Hide();
                _glow?.Hide();
                _core?.Hide();
                return;
            }

            var full = _horizontal ? _w : _h;
            var len = Mathf.Clamp(Mathf.RoundToInt(f * full), 1, full);
            var start = anchorLow ? 0 : full - len;
            var front = anchorLow ? len : start; // 선 시작에서 front 픽셀

            _lit.Color = lit;
            Place(_lit, start, len, 0, 0);
            if (_glow != null) {
                var glow = lit;
                glow.a = 0.35f;
                _glow.Color = glow;
                Place(_glow, start, len, -1, 2);
            }

            if (_core != null) {
                _core.Color = WireVisuals.Brighter(lit, 0.55f);
                // 두께 2에서는 위쪽/왼쪽 줄
                if (_horizontal) _core.Set(_x0 + start, _y0 + _h - 1, len, 1);
                else _core.Set(_x0, _y0 + start, 1, len);
            }

            if (f < 1f) {
                var headLen = Mathf.Min(4, len);
                _head.Color = pulse;
                Place(_head, anchorLow ? start + len - headLen : start, headLen, 0, 0);
            }
            else _head.Hide();
        }

        // 선 방향 offset부터 length, 수직 방향은 양쪽 pad만큼 확장
        private void Place(WireBar bar, int offset, int length, int padStart, int padExtra) {
            if (_horizontal) bar.Set(_x0 + offset, _y0 + padStart, length, _h + padExtra);
            else bar.Set(_x0 + padStart, _y0 + offset, _w + padExtra, length);
        }
    }
}

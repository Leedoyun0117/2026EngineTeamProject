using System.Collections.Generic;
using LDY.SignalWire.Core;
using UnityEngine;

namespace LDY.SignalWire {
    // 연결 하나의 실행 정보(그리기에 필요한 것만).
    internal sealed class WireLinkSpec {
        public int Id;                       // specs 목록 안의 번호
        public WireProbe Probe;
        public FlowFill Fill;
        public Color Lit;
        public List<WireCell> Cells;
        public bool HasSocket;               // 시작 칸이 지형이라 소스 바로 아래 윗면에 소켓이 있는가
        public int EndDirX, EndDirY;         // 마지막 칸에서 대상 쪽 방향(0,0이면 LED 없음)
        public int Steps => Cells.Count - 1;
        public float FillSteps => Fill.Progress * Steps;
    }

    // 씬 하나의 신호선 전체를 그린다: 합쳐진 선 구간, 노드, 소스 소켓, 대상 LED.
    // 팀원 오브젝트의 SpriteRenderer를 건드리지 않고 전부 자기 오브젝트로 그리므로, 다른 스크립트가 색을 덮어써도 영향이 없다.
    internal sealed class WireNetView : MonoBehaviour {
        private sealed class RunView {
            public NetRun Run;
            public LineVisual Line;
            public bool FirstIsLow;
        }

        private sealed class NodeView {
            public NetNode Node;
            public WireBar Border, Fill;
        }

        // 소켓·LED: 여러 연결이 같은 자리를 쓸 수 있다.
        private sealed class Indicator {
            public List<int> Links = new List<int>();
            public WireBar Border, Fill;
            public LineVisual Stub;
            public bool IsLed;
        }

        private readonly List<RunView> _runs = new List<RunView>();
        private readonly List<NodeView> _nodes = new List<NodeView>();
        private readonly List<Indicator> _indicators = new List<Indicator>();
        private List<WireLinkSpec> _specs;
        private WireVisuals _visuals;
        private Color _terrain;
        private bool _dirty = true;

        public void Build(WireNetwork net, List<WireLinkSpec> specs, WireSprites sprites, WireStyle style, WireVisuals visuals,
            IWireGrid grid, int layerId, int groundOrder, int airOrder, Color terrain) {
            _specs = specs;
            _visuals = visuals;
            _terrain = terrain;
            var ppu = style.PixelsPerUnit;
            var t = style.ThicknessPx;
            var lattice = style.Lattice;

            foreach (var run in net.Runs) {
                var a = run.Cells[0];
                var b = run.Cells[run.Cells.Count - 1];
                var horizontal = run.Horizontal;
                int x0, y0, w, h;
                bool firstIsLow;
                if (horizontal) {
                    var ax = lattice.CenterX(a);
                    var bx = lattice.CenterX(b);
                    x0 = Mathf.Min(ax, bx) - t / 2;
                    w = Mathf.Abs(bx - ax) + t;
                    y0 = lattice.CenterY(a) - t / 2;
                    h = t;
                    firstIsLow = ax <= bx;
                }
                else {
                    var ay = lattice.CenterY(a);
                    var by = lattice.CenterY(b);
                    y0 = Mathf.Min(ay, by) - t / 2;
                    h = Mathf.Abs(by - ay) + t;
                    x0 = lattice.CenterX(a) - t / 2;
                    w = t;
                    firstIsLow = ay <= by;
                }

                var order = run.Air ? airOrder : groundOrder;
                _runs.Add(new RunView {
                    Run = run, FirstIsLow = firstIsLow,
                    Line = new LineVisual(transform, sprites, ppu, layerId, run.Air, horizontal, x0, y0, w, h, order, terrain, visuals)
                });
            }

            var nodeFill = WireVisuals.Groove(terrain);
            foreach (var node in net.Nodes) {
                var cx = lattice.CenterX(node.Cell);
                var cy = lattice.CenterY(node.Cell);
                var view = new NodeView {
                    Node = node,
                    Border = new WireBar(transform, "NodeBorder", sprites, ppu, layerId, groundOrder + 5),
                    Fill = new WireBar(transform, "Node", sprites, ppu, layerId, groundOrder + 6)
                };
                view.Border.Color = visuals.Outline;
                view.Border.Set(cx - 2, cy - 2, 5, 5);
                view.Fill.Color = nodeFill;
                view.Fill.Set(cx - 1, cy - 1, 3, 3);
                _nodes.Add(view);
            }

            BuildSockets(sprites, ppu, layerId, groundOrder, airOrder, t, lattice, grid, terrain);
            BuildLeds(sprites, ppu, layerId, groundOrder, airOrder, t, lattice, grid, terrain);
            Refresh();
        }

        // 소스 바로 아래 지형 윗면의 12×4 소켓과, 거기서 선까지 내려가는 짧은 줄.
        private void BuildSockets(WireSprites sprites, int ppu, int layerId, int groundOrder, int airOrder, int t, WireLattice lattice,
            IWireGrid grid, Color terrain) {
            var byCell = new Dictionary<WireCell, Indicator>();
            foreach (var spec in _specs) {
                if (!spec.HasSocket) continue;
                var cell = spec.Cells[0];
                if (!byCell.TryGetValue(cell, out var ind)) {
                    ind = new Indicator();
                    var cx = lattice.CenterX(cell);
                    var top = lattice.TopY(cell);
                    ind.Border = null;
                    ind.Fill = new WireBar(transform, "Socket", sprites, ppu, layerId, groundOrder + 5);
                    ind.Fill.Color = WireVisuals.Groove(terrain);
                    ind.Fill.Set(cx - 6, top - 4, 12, 4);
                    var lineY = lattice.CenterY(cell);
                    var y0 = lineY - t / 2;
                    ind.Stub = new LineVisual(transform, sprites, ppu, layerId, false, false, cx - t / 2, y0, t, (top - 4) - y0, groundOrder, terrain, _visuals);
                    byCell[cell] = ind;
                    _indicators.Add(ind);
                }

                ind.Links.Add(spec.Id);
            }
        }

        // 대상 묶음에서 선이 닿는 옆면의 4×6 LED(1픽셀 어두운 테두리)와 거기로 가는 짧은 줄.
        private void BuildLeds(WireSprites sprites, int ppu, int layerId, int groundOrder, int airOrder, int t, WireLattice lattice,
            IWireGrid grid, Color terrain) {
            var byKey = new Dictionary<(WireCell, int, int), Indicator>();
            foreach (var spec in _specs) {
                if (spec.EndDirX == 0 && spec.EndDirY == 0) continue;
                var end = spec.Cells[spec.Cells.Count - 1];
                var key = (end, spec.EndDirX, spec.EndDirY);
                if (!byKey.TryGetValue(key, out var ind)) {
                    ind = new Indicator { IsLed = true };
                    var cx = lattice.CenterX(end);
                    var cy = lattice.CenterY(end);
                    var air = !grid.IsGround(end.X, end.Y);
                    var order = air ? airOrder : groundOrder;
                    int lx, ly, lw, lh;
                    int sx, sy, sw, sh;
                    bool horizontal = spec.EndDirX != 0;
                    if (horizontal) {
                        lw = 4;
                        lh = 6;
                        ly = cy - 3;
                        if (spec.EndDirX > 0) {
                            lx = lattice.RightX(end) - 4;
                            sx = cx - t / 2;
                            sw = lx - sx;
                        }
                        else {
                            lx = lattice.LeftX(end);
                            sx = lx + 4;
                            sw = (cx + t / 2) - sx;
                        }

                        sy = cy - t / 2;
                        sh = t;
                    }
                    else {
                        lw = 6;
                        lh = 4;
                        lx = cx - 3;
                        if (spec.EndDirY > 0) {
                            ly = lattice.TopY(end) - 4;
                            sy = cy - t / 2;
                            sh = ly - sy;
                        }
                        else {
                            ly = lattice.TopY(end) - ppu;
                            sy = ly + 4;
                            sh = (cy + t / 2) - sy;
                        }

                        sx = cx - t / 2;
                        sw = t;
                    }

                    ind.Border = new WireBar(transform, "LedBorder", sprites, ppu, layerId, order + 5);
                    ind.Border.Color = _visuals.Outline;
                    ind.Border.Set(lx - 1, ly - 1, lw + 2, lh + 2);
                    ind.Fill = new WireBar(transform, "Led", sprites, ppu, layerId, order + 6);
                    ind.Fill.Color = _visuals.LedOff;
                    ind.Fill.Set(lx, ly, lw, lh);
                    if (sw > 0 && sh > 0)
                        ind.Stub = new LineVisual(transform, sprites, ppu, layerId, air, horizontal, sx, sy, sw, sh, order, terrain, _visuals);
                    byKey[key] = ind;
                    _indicators.Add(ind);
                }

                ind.Links.Add(spec.Id);
            }
        }

        private void Update() {
            if (_specs == null) return;
            foreach (var spec in _specs)
                if (spec.Fill.Tick(Time.deltaTime, spec.Probe.IsOn()))
                    _dirty = true;
            if (_dirty) Refresh();
        }

        private void Refresh() {
            _dirty = false;

            foreach (var rv in _runs) {
                var best = 0f;
                var anchorLow = true;
                var lit = default(Color);
                foreach (var owner in rv.Run.Owners) {
                    var spec = _specs[owner.LinkId];
                    var f = WireNetwork.RunFraction(rv.Run, owner, spec.FillSteps, out var fromFirst);
                    if (f <= best) continue;
                    best = f;
                    anchorLow = fromFirst == rv.FirstIsLow;
                    lit = spec.Lit;
                }

                rv.Line.SetFill(best, anchorLow, lit, WireVisuals.Brighter(lit, 0.7f));
            }

            var nodeOff = WireVisuals.Groove(_terrain);
            foreach (var nv in _nodes) {
                var color = nodeOff;
                foreach (var (linkId, _) in nv.Node.Owners) {
                    if (!WireNetwork.NodeReached(nv.Node, linkId, _specs[linkId].FillSteps)) continue;
                    color = _specs[linkId].Lit;
                    break;
                }

                nv.Fill.Color = color;
            }

            foreach (var ind in _indicators) {
                Color? on = null;
                foreach (var id in ind.Links) {
                    var spec = _specs[id];
                    var reached = ind.IsLed ? spec.Fill.Progress >= 1f : spec.Fill.Progress > 0f;
                    if (!reached) continue;
                    on = ind.IsLed ? _visuals.LedOn : spec.Lit;
                    ind.Stub?.SetFill(1f, true, spec.Lit, spec.Lit);
                    break;
                }

                if (on == null) ind.Stub?.SetFill(0f, true, default, default);
                ind.Fill.Color = on ?? (ind.IsLed ? _visuals.LedOff : WireVisuals.Groove(_terrain));
            }
        }
    }
}

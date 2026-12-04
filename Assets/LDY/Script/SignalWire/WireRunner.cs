using System.Collections;
using System.Collections.Generic;
using System.Text;
using LDY.SignalWire.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace LDY.SignalWire {
    // 씬 하나에 하나. 첫 프레임이 지나 다른 스크립트가 초기 상태를 잡은 뒤 연결을 읽어 경로를 찾고 선 그물을 만든다.
    // 씬이 닫히면 같이 사라지므로 따로 정리할 것이 없다(스프라이트 자원만 OnDestroy에서 지운다).
    internal sealed class WireRunner : MonoBehaviour {
        private static readonly int[] Dx = { 1, -1, 0, 0 };
        private static readonly int[] Dy = { 0, 0, 1, -1 };

        private WireSprites _sprites;

        public void Begin(string stageId, WireStyle style, WireVisuals visuals) => StartCoroutine(Run(stageId, style, visuals));

        private IEnumerator Run(string stageId, WireStyle style, WireVisuals visuals) {
            yield return null;
            var scene = gameObject.scene;
            var inventory = WireInventory.Scan(scene, stageId);
            var terrain = TilemapTerrain.Build(scene);
            _sprites = new WireSprites(style.PixelsPerUnit);

            var layerId = terrain.HasRenderer ? terrain.SortingLayerId : 0;
            var groundOrder = (terrain.HasRenderer ? terrain.HighestOrder : 0) + visuals.SortingOffset;
            var airOrder = LowestGameplayOrder(scene, layerId) - 5;
            var world = WorldOf(stageId);
            var terrainColor = visuals.TerrainOf(world);

            var specs = new List<WireLinkSpec>();
            var inputs = new List<NetLinkInput>();
            var reuse = new Dictionary<int, HashSet<WireCell>>();
            var counts = new Dictionary<string, int>();
            var colorIndex = 0;
            var pathLogs = new List<string>();

            foreach (var link in inventory.Links) {
                var made = BuildLink(link, colorIndex, terrain, style, visuals, specs, inputs, reuse, pathLogs, inventory.Skipped);
                if (made == 0) continue;
                colorIndex++;
                counts.TryGetValue(link.SourceKind, out var n);
                counts[link.SourceKind] = n + 1;
            }

            WireNetwork net = null;
            if (specs.Count > 0) {
                net = WireNetwork.Build(inputs, terrain);
                var go = new GameObject("Wire Network");
                go.transform.SetParent(transform, false);
                go.AddComponent<WireNetView>().Build(net, specs, _sprites, style, visuals, terrain, layerId, groundOrder, airOrder, terrainColor);
            }

            WireDbg.Log($"{scene.name} (스테이지 {stageId ?? "?"}, 월드 {world}): 소스 {inventory.SourcesSeen}개(중계 {inventory.RelayCount}개) 중 연결 {inventory.Links.Count}개, " +
                        $"경로 {specs.Count}개, 합친 구간 {(net != null ? net.Runs.Count : 0)}개(공중 {(net != null ? net.Runs.FindAll(r => r.Air).Count : 0)}), " +
                        $"노드 {(net != null ? net.Nodes.Count : 0)}개, 제외 {inventory.Excluded.Count}개, 건너뜀 {inventory.Skipped.Count}개, " +
                        $"지형 타일맵 {terrain.MapCount}개, 정렬 지형 {groundOrder} / 공중 {airOrder}");
            foreach (var pair in counts) WireDbg.Log($"  종류 {pair.Key}: {pair.Value}개");
            foreach (var s in pathLogs) WireDbg.Log("  경로: " + s);
            foreach (var s in inventory.Skipped) WireDbg.Log("  건너뜀: " + s);
            foreach (var s in inventory.Excluded) WireDbg.Log("  제외: " + s);
        }

        private static int WorldOf(string stageId) {
            if (string.IsNullOrEmpty(stageId)) return 1;
            var dash = stageId.IndexOf('-');
            return dash > 0 && int.TryParse(stageId.Substring(0, dash), out var w) && w > 0 ? w : 1;
        }

        // 선(공중 케이블)은 오브젝트 뒤에 둬야 해서, 씬의 스프라이트·타일맵 중 가장 뒤 정렬값(배경 벽지는 제외)을 구한다.
        private static int LowestGameplayOrder(UnityEngine.SceneManagement.Scene scene, int layerId) {
            var lowest = 0;
            foreach (var sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (sr != null && sr.gameObject.scene == scene && sr.sortingLayerID == layerId && sr.sortingOrder > -50 && sr.sortingOrder < lowest)
                    lowest = sr.sortingOrder;
            foreach (var tr in Object.FindObjectsByType<TilemapRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (tr != null && tr.gameObject.scene == scene && tr.sortingLayerID == layerId && tr.sortingOrder > -50 && tr.sortingOrder < lowest)
                    lowest = tr.sortingOrder;
            return lowest;
        }

        // 연결 하나를 경로(대상 묶음마다 하나)로 바꾼다. 만든 경로 수를 돌려준다.
        private int BuildLink(WireLink link, int colorIndex, TilemapTerrain terrain, WireStyle style, WireVisuals visuals,
            List<WireLinkSpec> specs, List<NetLinkInput> inputs, Dictionary<int, HashSet<WireCell>> reuse, List<string> pathLogs,
            List<string> skipped) {
            var probe = new WireProbe(link.Watch, link.Flag);
            if (!probe.HasSignal) {
                skipped.Add(link.Describe() + ": 작동 감지 수단 없음");
                return 0;
            }

            var boxes = new List<WireBox>();
            var targetKeys = new List<int>();
            foreach (var target in link.Targets) {
                if (!WireBoxBuilder.TryBuild(target, link.BoundsExclude, out var box)) continue;
                boxes.Add(box);
                targetKeys.Add(target.GetInstanceID());
            }

            foreach (var p in link.FixedPoints) {
                boxes.Add(WireBox.AroundPoint(p.x, p.y, 0.25f));
                targetKeys.Add(Mathf.RoundToInt(p.x * 100f) * 100003 + Mathf.RoundToInt(p.y * 100f));
            }

            if (boxes.Count == 0) {
                skipped.Add(link.Describe() + ": 대상 상자를 만들지 못함");
                return 0;
            }

            // 시작: 소스 바로 아래 지형 칸(없으면 소스 칸 그대로, 소켓 없음).
            var start = StartCell(link, terrain, out var hasSocket);
            var sourceKey = link.Source.gameObject.GetInstanceID();
            if (!reuse.TryGetValue(sourceKey, out var used)) reuse[sourceKey] = used = new HashSet<WireCell>();

            var lit = SourceColor.TryRead(link.Source.gameObject, out var read) ? read : visuals.LitFor(colorIndex);
            var made = 0;
            foreach (var cluster in WireClusters.Merge(boxes, style.MergeGap)) {
                var x0 = Mathf.FloorToInt(cluster.MinX + 0.001f);
                var y0 = Mathf.FloorToInt(cluster.MinY + 0.001f);
                var x1 = Mathf.Max(x0, Mathf.CeilToInt(cluster.MaxX - 0.001f) - 1);
                var y1 = Mathf.Max(y0, Mathf.CeilToInt(cluster.MaxY - 0.001f) - 1);
                var cells = GridRouter.Find(terrain, start, x0, y0, x1, y1, style.Costs, used);
                if (cells == null) {
                    skipped.Add(link.Describe() + $": 경로를 찾지 못함(시작 {start}, 대상 칸 {x0},{y0}~{x1},{y1})");
                    continue;
                }

                foreach (var c in cells) used.Add(c);
                var spec = new WireLinkSpec {
                    Id = specs.Count, Probe = probe, Fill = new FlowFill(style.TravelSeconds), Lit = lit, Cells = cells, HasSocket = hasSocket
                };
                EndDirection(cells, x0, y0, x1, y1, out spec.EndDirX, out spec.EndDirY);
                specs.Add(spec);
                inputs.Add(new NetLinkInput { Id = spec.Id, SourceKey = sourceKey, TargetKeys = targetKeys, Cells = cells });
                pathLogs.Add(DescribePath(link, spec, terrain));
                made++;
            }

            return made;
        }

        private static WireCell StartCell(WireLink link, TilemapTerrain terrain, out bool hasSocket) {
            hasSocket = false;
            var center = (Vector2)link.Source.transform.position;
            var bottom = center.y;
            if (WireBoxBuilder.TryBuild(link.Source.gameObject, null, out var box)) {
                center = new Vector2(box.CenterX, box.CenterY);
                bottom = box.MinY;
            }

            var cx = Mathf.FloorToInt(center.x);
            var top = Mathf.FloorToInt(bottom - 0.02f);
            for (var dy = 0; dy <= 6; dy++) {
                if (!terrain.IsGround(cx, top - dy)) continue;
                hasSocket = true;
                return new WireCell(cx, top - dy);
            }

            return new WireCell(cx, Mathf.FloorToInt(center.y));
        }

        // 마지막 칸 옆에서 대상 사각형에 맞닿은 방향(마지막으로 움직인 방향을 먼저 본다).
        private static void EndDirection(List<WireCell> cells, int x0, int y0, int x1, int y1, out int dirX, out int dirY) {
            dirX = 0;
            dirY = 0;
            var end = cells[cells.Count - 1];
            var order = new List<int> { 0, 1, 2, 3 };
            if (cells.Count > 1) {
                var prev = cells[cells.Count - 2];
                for (var d = 0; d < 4; d++)
                    if (end.X - prev.X == Dx[d] && end.Y - prev.Y == Dy[d]) {
                        order.Remove(d);
                        order.Insert(0, d);
                        break;
                    }
            }

            foreach (var d in order) {
                var nx = end.X + Dx[d];
                var ny = end.Y + Dy[d];
                if (nx < x0 || nx > x1 || ny < y0 || ny > y1) continue;
                dirX = Dx[d];
                dirY = Dy[d];
                return;
            }
        }

        // 칸 목록을 G(지형)/A(공중) 표시와 함께 한 줄로. 2-3, 1-5, 3-3 경로가 어떻게 나왔는지 로그로 확인하는 용도.
        private static string DescribePath(WireLink link, WireLinkSpec spec, TilemapTerrain terrain) {
            var sb = new StringBuilder();
            sb.Append(link.SourceKind).Append(" '").Append(link.Source.name).Append("' #").Append(spec.Id).Append(" ")
                .Append(spec.Cells.Count).Append("칸").Append(spec.HasSocket ? " 소켓O" : " 소켓X")
                .Append(" LED방향(").Append(spec.EndDirX).Append(',').Append(spec.EndDirY).Append("): ");
            var air = 0;
            foreach (var c in spec.Cells) {
                var ground = terrain.IsGround(c.X, c.Y);
                if (!ground) air++;
                sb.Append(c.X).Append(',').Append(c.Y).Append(ground ? 'G' : 'A').Append(' ');
            }

            sb.Append("(공중 ").Append(air).Append("칸)");
            return sb.ToString();
        }

        private void OnDestroy() => _sprites?.Dispose();
    }
}

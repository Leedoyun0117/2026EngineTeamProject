using System.Collections.Generic;
using LDY.SignalWire.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace LDY.SignalWire {
    // 씬의 지형 타일맵을 읽어 경로 계산에 "이 칸이 지형인가"를 알려 준다. 막는 콜라이더가 있는 타일맵(Ground)을 지형으로 본다.
    // 칸 (x, y)는 월드 [x, x+1) × [y, y+1)이고, 타일 한 칸은 1×1 월드 단위로 가정한다.
    internal sealed class TilemapTerrain : IWireGrid {
        private readonly List<Tilemap> _maps = new List<Tilemap>();

        // 씬 타일맵 렌더러 중 가장 앞쪽 정렬값(선을 이 바로 앞에 그린다). 없으면 HasRenderer=false.
        public int SortingLayerId { get; private set; }
        public int HighestOrder { get; private set; }
        public bool HasRenderer { get; private set; }

        public int MapCount => _maps.Count;

        public static TilemapTerrain Build(Scene scene) {
            var terrain = new TilemapTerrain();
            var all = new List<Tilemap>();
            foreach (var map in Object.FindObjectsByType<Tilemap>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
                if (map == null || map.gameObject.scene != scene) continue;
                all.Add(map);
                if (map.TryGetComponent<TilemapCollider2D>(out var col) && !col.isTrigger && !col.usedByEffector)
                    terrain._maps.Add(map);
            }

            if (terrain._maps.Count == 0) terrain._maps.AddRange(all);
            foreach (var map in all) terrain.TrackSorting(map);
            return terrain;
        }

        private void TrackSorting(Tilemap map) {
            if (!map.TryGetComponent<TilemapRenderer>(out var r)) return;
            var value = SortingLayer.GetLayerValueFromID(r.sortingLayerID);
            var best = HasRenderer ? SortingLayer.GetLayerValueFromID(SortingLayerId) : int.MinValue;
            if (!HasRenderer || value > best || (value == best && r.sortingOrder > HighestOrder)) {
                SortingLayerId = r.sortingLayerID;
                HighestOrder = r.sortingOrder;
                HasRenderer = true;
            }
        }

        public bool IsGround(int x, int y) {
            var world = new Vector3(x + 0.5f, y + 0.5f, 0f);
            foreach (var map in _maps)
                if (map.HasTile(map.WorldToCell(world)))
                    return true;
            return false;
        }
    }
}

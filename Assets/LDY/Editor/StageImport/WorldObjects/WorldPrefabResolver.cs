using LDY.StageImport.Core;
using UnityEditor;
using UnityEngine;

namespace LDY.StageImportEditor {
    // custom 칸에 놓을 프리팹을 월드 오브젝트 표로 고른다. 칸이 연결돼 있으면 월드 Variant, 빈칸이면 대응표 그대로(없으면 분홍).
    internal readonly struct WorldPlacement {
        public WorldPlacement(GameObject prefab, PlaceAnchor anchor, bool fromWorldMap) {
            Prefab = prefab;
            Anchor = anchor;
            FromWorldMap = fromWorldMap;
        }

        public GameObject Prefab { get; }
        public PlaceAnchor Anchor { get; }
        public bool FromWorldMap { get; }
    }

    internal static class WorldPrefabResolver {
        public static WorldPlacement For(CustomBlockMap.Entry entry, int world) {
            var mapped = entry.prefab != null ? AssetDatabase.GetAssetPath(entry.prefab) : null;
            var path = WorldObjectRules.PrefabFor(entry.name, mapped, world, WorldObjectAssets.Ready, out var cell);
            if (cell == null || path == mapped) return new WorldPlacement(entry.prefab, PlaceAnchor.Center, false);
            return new WorldPlacement(AssetDatabase.LoadAssetAtPath<GameObject>(path), cell.Anchor, true);
        }
    }
}

using LDY.FlowEditor;
using LDY.StageImport.Core;
using UnityEditor;
using UnityEngine.Tilemaps;

namespace LDY.StageImportEditor {
    // 매핑 표는 WorldGroundMap 한 곳에서 관리
    internal static class WorldGroundTile {
        // 표에 없는 월드는 경고 후 1월드 지형으로 대체, 에셋이 아직 없으면 null
        public static TileBase For(int world, FlowLog log) {
            var path = WorldGroundMap.PathFor(world, out var fellBack);
            if (fellBack) log.Warn($"월드 {world}의 지형 매핑이 없어 {path}로 대체");
            var tile = AssetDatabase.LoadAssetAtPath<TileBase>(path);
            if (tile == null) log.Warn($"월드 {world} 지형 타일 에셋이 아직 없음: {path}");
            return tile;
        }
    }
}

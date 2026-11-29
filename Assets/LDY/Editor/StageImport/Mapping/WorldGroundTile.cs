using LDY.FlowEditor;
using LDY.StageImport.Core;
using UnityEditor;
using UnityEngine.Tilemaps;

namespace LDY.StageImportEditor {
    // 월드 번호 → 지형 룰타일 에셋. 매핑 표는 WorldGroundMap 한 곳에 있다.
    internal static class WorldGroundTile {
        // 월드 전용 지형을 돌려준다. 표에 없는 월드는 1월드 지형으로 대체하며 경고하고, 에셋이 아직 없으면 null.
        public static TileBase For(int world, FlowLog log) {
            var path = WorldGroundMap.PathFor(world, out var fellBack);
            if (fellBack) log.Warn($"월드 {world}의 지형 매핑이 없어 {path}로 대체");
            var tile = AssetDatabase.LoadAssetAtPath<TileBase>(path);
            if (tile == null) log.Warn($"월드 {world} 지형 타일 에셋이 아직 없음: {path}");
            return tile;
        }
    }
}

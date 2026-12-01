using System.Linq;
using LDY.StageImport.Core;
using UnityEditor;
using UnityEngine;

namespace LDY.StageImportEditor {
    // 표의 칸이 지금 프로젝트에서 어떤 상태인지(그림·Variant 유무). 규칙(WorldObjectRules)에 넘길 판정 함수도 여기서 만든다.
    internal static class WorldObjectAssets {
        public static bool ArtExists(string artPath) => !string.IsNullOrEmpty(artPath) && AssetImporter.GetAtPath(artPath) != null;

        // 그림이 하나라도 없으면 빈칸(원본 유지).
        public static bool ArtReady(WorldObjectCell cell) => cell.Parts.Count > 0 && cell.Parts.All(p => ArtExists(p.ArtPath));

        public static bool VariantExists(WorldObjectCell cell) => AssetDatabase.LoadAssetAtPath<GameObject>(cell.VariantPath) != null;

        // 임포터·Rebind용: 그림이 있고 Variant도 만들어졌다.
        public static bool Ready(WorldObjectCell cell) => ArtReady(cell) && VariantExists(cell);

        public static string Status(WorldObjectCell cell) {
            if (!ArtReady(cell))
                return "빈칸(그림 없음: " + string.Join(", ", cell.Parts.Where(p => !ArtExists(p.ArtPath)).Select(p => p.ArtPath)) + ")";
            return VariantExists(cell) ? "연결됨" : "그림 있음, Variant 아직 없음";
        }
    }
}

using System.Linq;
using LDY.StageImport.Core;
using UnityEditor;
using UnityEngine;

namespace LDY.StageImportEditor {
    // 표 칸의 현재 상태(그림·Variant 유무) + WorldObjectRules에 넘길 판정 함수
    internal static class WorldObjectAssets {
        public static bool ArtExists(string artPath) => !string.IsNullOrEmpty(artPath) && AssetImporter.GetAtPath(artPath) != null;

        // 그림 하나라도 없으면 빈칸 취급(원본 유지)
        public static bool ArtReady(WorldObjectCell cell) => cell.Parts.Count > 0 && cell.Parts.All(p => ArtExists(p.ArtPath));

        public static bool VariantExists(WorldObjectCell cell) => AssetDatabase.LoadAssetAtPath<GameObject>(cell.VariantPath) != null;

        // 임포터·Rebind용: 그림 + Variant 모두 준비됨
        public static bool Ready(WorldObjectCell cell) => ArtReady(cell) && VariantExists(cell);

        public static string Status(WorldObjectCell cell) {
            if (!ArtReady(cell))
                return "빈칸(그림 없음: " + string.Join(", ", cell.Parts.Where(p => !ArtExists(p.ArtPath)).Select(p => p.ArtPath)) + ")";
            return VariantExists(cell) ? "연결됨" : "그림 있음, Variant 아직 없음";
        }
    }
}

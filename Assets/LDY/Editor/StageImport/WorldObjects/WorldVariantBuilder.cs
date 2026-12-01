using System.Text;
using LDY.FlowEditor;
using LDY.StageImport.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LDY.StageImportEditor {
    // 표의 칸 하나 → LDY Variant. 없으면 바탕의 Variant로 만들고, 있으면 그 에셋을 열어 그림만 갱신한다(같은 경로 → GUID 유지).
    // 바탕(팀원 원본)은 읽기만 한다.
    internal static class WorldVariantBuilder {
        public static bool Build(WorldObjectCell cell, StringBuilder report) {
            report.AppendLine($"\n== {WorldObjectMap.Info(cell.Kind).Label} 월드 {cell.World}: {cell.VariantPath}");
            if (!cell.VariantPath.StartsWith("Assets/LDY/")) { report.AppendLine("중단: LDY 밖의 경로는 쓰지 않음"); return false; }
            var info = WorldObjectMap.Info(cell.Kind);
            if (info.HasNewBase && !WorldBasePrefabs.Ensure(info, report)) return false;
            var basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(cell.BasePath);
            if (basePrefab == null) { report.AppendLine("중단: 바탕 프리팹 없음: " + cell.BasePath); return false; }

            bool existed = AssetDatabase.LoadAssetAtPath<GameObject>(cell.VariantPath) != null;
            string guidBefore = existed ? AssetDatabase.AssetPathToGUID(cell.VariantPath) : null;
            if (existed) {
                if (!IsVariantOf(cell)) { report.AppendLine("중단: 기존 에셋이 바탕의 Variant가 아님 → 건드리지 않음"); return false; }
                var root = PrefabUtility.LoadPrefabContents(cell.VariantPath);
                try {
                    if (!ApplyParts(root, cell, report) || !Save(root, cell, report)) return false;
                } finally {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            } else {
                FlowPaths.EnsureFolder(WorldObjectPaths.VariantFolder);
                // 열려 있는 씬을 더럽히지 않도록 프리뷰 씬에서 만든다.
                var preview = EditorSceneManager.NewPreviewScene();
                try {
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab, preview);
                    if (!ApplyParts(instance, cell, report) || !Save(instance, cell, report)) return false;
                } finally {
                    EditorSceneManager.ClosePreviewScene(preview);
                }
            }

            if (!IsVariantOf(cell)) { report.AppendLine("중단: 저장한 에셋이 바탕의 Variant가 아님 → 확인 필요"); return false; }
            string guidAfter = AssetDatabase.AssetPathToGUID(cell.VariantPath);
            if (existed && guidAfter != guidBefore) { report.AppendLine($"중단: GUID가 바뀜 {guidBefore} → {guidAfter}"); return false; }
            report.AppendLine((existed ? "갱신" : "생성") + $": Variant of {cell.BasePath} (GUID {guidAfter}), 놓는 기준 {cell.Anchor}");
            return true;
        }

        public static bool IsVariantOf(WorldObjectCell cell) {
            var variant = AssetDatabase.LoadAssetAtPath<GameObject>(cell.VariantPath);
            if (variant == null || PrefabUtility.GetPrefabAssetType(variant) != PrefabAssetType.Variant) return false;
            var source = PrefabUtility.GetCorrespondingObjectFromSource(variant);
            return source != null && AssetDatabase.GetAssetPath(source) == cell.BasePath;
        }

        private static bool ApplyParts(GameObject root, WorldObjectCell cell, StringBuilder report) {
            foreach (var part in cell.Parts)
                if (!PartArtApplier.Apply(root, cell, part, report))
                    return false;
            return !cell.Hazard || HazardChild.Ensure(root, report);
        }

        private static bool Save(GameObject root, WorldObjectCell cell, StringBuilder report) {
            PrefabUtility.SaveAsPrefabAsset(root, cell.VariantPath, out bool saved);
            if (!saved) report.AppendLine("중단: 저장 실패");
            return saved;
        }
    }
}

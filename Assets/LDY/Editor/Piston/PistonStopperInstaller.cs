using System.Text;
using LDY.Piston;
using LDY.StageImport.Core;
using UnityEditor;
using UnityEngine;

namespace LDY.PistonEditor {
    // LDY 상자 Variant(BoxStage1/2/3_LDY)에 PistonStopper를 붙인다. 원본(Main) 상자는 건드리지 않는다.
    internal static class PistonStopperInstaller {
        public static void Apply(StringBuilder report) {
            report.AppendLine("\n[상자 Variant]");
            foreach (var spec in WorldBoxMap.All) {
                var path = spec.VariantPath;
                if (!path.StartsWith("Assets/LDY/")) {
                    report.AppendLine($"  {path}: LDY 밖 → 건너뜀");
                    continue;
                }

                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) {
                    report.AppendLine($"  {path}: 없음 → 'LDY/Objects/Create World Box Variants' 먼저 실행");
                    continue;
                }

                var root = PrefabUtility.LoadPrefabContents(path);
                try {
                    if (root.GetComponent<PistonStopper>() != null) {
                        report.AppendLine($"  {path}: 이미 PistonStopper 있음");
                        continue;
                    }

                    root.AddComponent<PistonStopper>();
                    PrefabUtility.SaveAsPrefabAsset(root, path, out var saved);
                    report.AppendLine($"  {path}: PistonStopper {(saved ? "추가" : "✗ 저장 실패")}");
                } finally {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
        }
    }
}

using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace LDY.TilesEditor {
    /// <summary>
    /// Stage1_Ground를 복사해 Stage2_Ground / Stage3_Ground 룰타일을 만든다.
    /// 규칙 i → tileset_stage{N}_i, 기본 → tileset_stage{N}_5. Stage1_Ground 자체는 읽기만 한다.
    /// 이미 있으면 새로 만들지 않는다. 수동 실행 전용. 되돌리기: 생성된 Stage{N}_Ground.asset 삭제.
    /// </summary>
    public static class StageGroundRuleTileCreator {
        [MenuItem("LDY/Tiles/Create Stage Ground RuleTiles (2,3)")]
        public static void Run() {
            var report = new StringBuilder("[StageGroundRuleTiles]\n");
            var stage1 = StageGroundRules.Spec(1);

            // 원본 1스테이지 룰타일의 이웃 조건이 맞는지 먼저 본다 (복사본은 같은 조건을 물려받는다).
            var detail = new StringBuilder();
            if (!StageGroundRules.Analyze(stage1, detail, out _, out _, out _)) {
                Debug.LogError("[StageGroundRuleTiles] Stage1_Ground 검증 실패 → 중단\n" + detail);
                return;
            }

            bool ok = true;
            foreach (int world in new[] { 2, 3 }) {
                bool one = CreateOne(StageGroundRules.Spec(world), stage1, report);
                report.AppendLine(one ? $"→ Stage{world} 성공" : $"→ Stage{world} 실패 (위 메시지에서 중단, 에셋/폴더 만들지 않음)");
                ok &= one;
            }
            if (ok) Debug.Log(report.ToString()); else Debug.LogError(report + "→ 일부 실패");
        }

        static bool CreateOne(GroundSpec spec, GroundSpec stage1, StringBuilder report) {
            report.AppendLine($"\n== {spec.TileName} ({spec.GroundPath})");
            if (AssetDatabase.LoadMainAssetAtPath(spec.GroundPath) != null) {
                report.AppendLine("이미 있음 → 새로 만들지 않음");
                return true;
            }

            // 시트 슬라이스가 먼저 있어야 한다 (Setup Stage Tilesets 먼저 실행).
            if (AssetDatabase.LoadMainAssetAtPath(spec.SheetPath) == null) {
                report.AppendLine("중단: 타일셋 시트가 없음(또는 임포트 안 됨): " + spec.SheetPath);
                return false;
            }
            var sheetReport = new StringBuilder();
            if (!StageGroundRules.LoadSheetSprites(spec, sheetReport, out var sprites)) {
                int sliced = AssetDatabase.LoadAllAssetRepresentationsAtPath(spec.SheetPath).OfType<Sprite>()
                    .Count(s => s.name.StartsWith(spec.SpritePrefix));
                report.AppendLine($"중단: 시트 슬라이스 부족 ({spec.SpritePrefix}* {sliced}개, 필요 0~{StageGroundRules.RuleCount - 1}) " +
                                  "→ 'LDY/Tiles/Setup Stage Tileset (3 only)' 또는 '(2,3)'을 먼저 실행:\n" + sheetReport);
                return false;
            }

            string dir = System.IO.Path.GetDirectoryName(spec.GroundPath).Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(dir)) {
                string parent = System.IO.Path.GetDirectoryName(dir).Replace('\\', '/');
                string guid = AssetDatabase.IsValidFolder(parent) ? AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(dir)) : "";
                if (string.IsNullOrEmpty(guid) || !AssetDatabase.IsValidFolder(dir)) {
                    report.AppendLine("중단: 폴더를 만들지 못함: " + dir);
                    return false;
                }
                report.AppendLine("폴더 생성: " + dir);
            }
            if (!AssetDatabase.CopyAsset(stage1.GroundPath, spec.GroundPath)) {
                report.AppendLine("중단: 복사 실패: " + stage1.GroundPath + " → " + spec.GroundPath);
                return false;
            }

            var analysis = new StringBuilder();
            if (!StageGroundRules.Analyze(spec, analysis, out var so, out sprites, out var tile)) {
                // 남겨두면 다음 실행 때 '이미 있음'으로 조용히 통과하므로 되돌린다.
                AssetDatabase.DeleteAsset(spec.GroundPath);
                report.AppendLine("중단: 복사본 검증 실패(이웃 조건 불일치) → 복사본 삭제함:\n" + analysis);
                return false;
            }
            StageGroundRules.Reassign(so, sprites, tile);
            report.AppendLine("생성 완료: 규칙 0~15 → " + spec.SpriteName(0) + "~15, 기본 → " + spec.SpriteName(StageGroundRules.InnerIndex));
            return true;
        }
    }
}

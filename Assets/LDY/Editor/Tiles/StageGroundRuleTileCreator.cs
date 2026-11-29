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
            foreach (int world in new[] { 2, 3 }) ok &= CreateOne(StageGroundRules.Spec(world), stage1, report);
            if (ok) Debug.Log(report.ToString()); else Debug.LogError(report + "→ 일부 실패");
        }

        static bool CreateOne(GroundSpec spec, GroundSpec stage1, StringBuilder report) {
            report.AppendLine($"\n== {spec.TileName} ({spec.GroundPath})");
            if (AssetDatabase.LoadMainAssetAtPath(spec.GroundPath) != null) {
                report.AppendLine("이미 있음 → 새로 만들지 않음");
                return true;
            }

            // 시트 슬라이스가 먼저 있어야 한다 (Setup Stage Tilesets 먼저 실행).
            var sheetReport = new StringBuilder();
            if (!StageGroundRules.LoadSheetSprites(spec, sheetReport, out var sprites)) {
                report.AppendLine("시트 스프라이트 누락 → 'Setup Stage Tilesets (2,3)'를 먼저 실행:\n" + sheetReport);
                return false;
            }

            string dir = System.IO.Path.GetDirectoryName(spec.GroundPath).Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/LDY/Tiles", "Stage" + spec.World);
            if (!AssetDatabase.CopyAsset(stage1.GroundPath, spec.GroundPath)) {
                report.AppendLine("복사 실패: " + stage1.GroundPath);
                return false;
            }

            var analysis = new StringBuilder();
            if (!StageGroundRules.Analyze(spec, analysis, out var so, out sprites, out var tile)) {
                report.AppendLine("복사본 검증 실패(이웃 조건 불일치):\n" + analysis);
                return false;
            }
            StageGroundRules.Reassign(so, sprites, tile);
            report.AppendLine("생성 완료: 규칙 0~15 → " + spec.SpriteName(0) + "~15, 기본 → " + spec.SpriteName(StageGroundRules.InnerIndex));
            return true;
        }
    }
}

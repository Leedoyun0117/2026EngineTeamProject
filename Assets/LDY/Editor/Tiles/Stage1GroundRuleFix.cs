using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace LDY.TilesEditor {
    /// <summary>
    /// Stage1_Ground 룰타일: 규칙 i 스프라이트 = tileset_stage1_i, 기본 스프라이트 = tileset_stage1_5 로 재지정.
    /// 검증·재지정 로직은 StageGroundRules(월드 번호 공통)를 쓴다. 모든 메뉴는 수동 실행 전용.
    /// 되돌리기: _incoming/tiles/backup/Stage1_Ground.asset 을 원래 경로로 복사.
    /// </summary>
    public static class Stage1GroundRuleFix {
        static readonly GroundSpec Spec = StageGroundRules.Spec(1);

        [MenuItem("LDY/Tiles/Fix Stage1 Ground (Dry Run)")]
        public static void DryRun() {
            var report = new StringBuilder("[Stage1GroundFix] Dry Run\n");
            bool ok = StageGroundRules.Analyze(Spec, report, out _, out _, out _);
            report.AppendLine(ok ? "→ Apply 가능" : "→ Apply 불가 (위 문제 해결 필요)");

            var scenes = StageGroundRules.FindUsers(Spec, "t:Scene");
            report.AppendLine("\n[Stage1_Ground를 쓰는 씬]");
            report.AppendLine("  LDY 소유:");
            foreach (var s in scenes.Where(StageGroundRules.IsLdy)) report.AppendLine("    " + s);
            report.AppendLine("  그 외(소유자에게 요청 필요):");
            foreach (var s in scenes.Where(p => !StageGroundRules.IsLdy(p))) report.AppendLine("    [" + StageGroundRules.Owner(s) + "] " + s);

            var prefabs = StageGroundRules.FindUsers(Spec, "t:Prefab");
            report.AppendLine("\n[참고: Stage1_Ground를 쓰는 프리팹 (이번 메뉴는 수정하지 않음)]");
            foreach (var p in prefabs) report.AppendLine("    [" + StageGroundRules.Owner(p) + "] " + p);
            Debug.Log(report.ToString());
        }

        [MenuItem("LDY/Tiles/Fix Stage1 Ground (Apply)")]
        public static void Apply() {
            var report = new StringBuilder("[Stage1GroundFix] Apply\n");
            if (!StageGroundRules.Analyze(Spec, report, out var so, out var sprites, out var tile)) {
                Debug.LogError(report + "→ 검증 실패: 적용하지 않음.");
                return;
            }
            if (!EditorUtility.DisplayDialog("Stage1_Ground 스프라이트 재지정",
                    "규칙 0~15의 스프라이트를 tileset_stage1_0~15로, 기본 스프라이트를 tileset_stage1_5로 바꿉니다.\n" +
                    "실행 전 " + StageGroundRules.BackupDir + "/Stage1_Ground.asset 에 백업합니다.", "적용", "취소")) return;

            string backup = StageGroundRules.BackupAsset(Spec);
            StageGroundRules.Reassign(so, sprites, tile);
            Debug.Log("[Stage1GroundFix] 적용 완료. 백업: " + backup);
        }

        [MenuItem("LDY/Tiles/Refresh Stage1 Tilemaps (LDY Scenes)")]
        public static void RefreshScenes() {
            var all = StageGroundRules.FindUsers(Spec, "t:Scene");
            var mine = all.Where(StageGroundRules.IsLdy).ToList();
            var others = all.Where(p => !StageGroundRules.IsLdy(p)).ToList();
            if (mine.Count == 0) { Debug.Log("[Stage1GroundFix] 대상 LDY 씬 없음."); return; }

            if (!EditorUtility.DisplayDialog("Stage1 Tilemap 새로고침",
                    "다음 LDY 씬을 열어 RefreshAllTiles 후 변경된 경우만 저장합니다:\n\n" + string.Join("\n", mine), "진행", "취소")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var setup = EditorSceneManager.GetSceneManagerSetup();
            var ground = AssetDatabase.LoadAssetAtPath<TileBase>(Spec.GroundPath);
            var report = new StringBuilder("[Stage1GroundFix] Refresh 결과\n");
            try {
                foreach (string path in mine) {
                    var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                    int changedCells = 0, maps = 0;
                    foreach (var tm in Object.FindObjectsByType<Tilemap>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
                        if (tm.gameObject.scene != scene || !tm.ContainsTile(ground)) continue;
                        maps++;
                        var before = new Dictionary<Vector3Int, Sprite>();
                        foreach (var c in tm.cellBounds.allPositionsWithin) if (tm.HasTile(c)) before[c] = tm.GetSprite(c);
                        tm.RefreshAllTiles();
                        foreach (var kv in before) if (tm.GetSprite(kv.Key) != kv.Value) changedCells++;
                    }
                    if (changedCells > 0) {
                        EditorSceneManager.MarkSceneDirty(scene);
                        EditorSceneManager.SaveScene(scene);
                    }
                    report.AppendLine($"  {path}: Tilemap {maps}개, 바뀐 셀 {changedCells}" + (changedCells > 0 ? " → 저장" : " → 저장 안 함"));
                }
            } finally {
                if (setup.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(setup);
            }
            report.AppendLine("\n[건너뜀 — 소유자에게 요청 필요]");
            foreach (var p in others) report.AppendLine("  [" + StageGroundRules.Owner(p) + "] " + p);
            Debug.Log(report.ToString());
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace LDY.StageImportEditor {
    /// <summary>
    /// 열린 씬의 Ground 타일맵에서 정해 둔 칸만 지운다(프리셋). 다른 타일맵·오브젝트는 건드리지 않고 Dry Run에 보인다.
    /// 프리셋 "2-2 피스톤 #1 방": x94 y2~4 기둥 타일을 지워 3×3 피스톤 머리가 방 바닥(y2~4)에 놓이고 천장(y8) 아래까지 3칸 올라가게 한다.
    /// Apply는 Undo 한 번으로 되돌릴 수 있고 씬을 저장하지 않는다. 피스톤 자체는 Set Selected Piston Direction 메뉴로 옮긴다.
    /// </summary>
    public static class GroundCellFix {
        private const string Root = "LDY/Objects/2-2 Piston #1 Room/";
        private const string GroundName = "Ground";
        private const float LargeObject = 8f;   // 이보다 큰 렌더러(배경 등)는 칸 검사에서 따로 적고 경고하지 않는다

        private sealed class Preset {
            public string Title;
            public string SceneName;
            public Vector3Int[] Clear;   // 지울 Ground 칸
            public RectInt HeadTarget;   // 머리가 놓일 칸 범위(검사만)
        }

        private static readonly Preset Room22 = new Preset {
            Title = "2-2 피스톤 #1 방: x94 y2~4 Ground 제거",
            SceneName = "Stage2-2_2-2",
            Clear = new[] { new Vector3Int(94, 2, 0), new Vector3Int(94, 3, 0), new Vector3Int(94, 4, 0) },
            HeadTarget = new RectInt(93, 2, 3, 3)
        };

        [MenuItem(Root + "Clear Ground x94 y2-4 (Dry Run)", priority = 100)]
        private static void DryRun() => Run(Room22, false);

        [MenuItem(Root + "Clear Ground x94 y2-4 (Apply)", priority = 101)]
        private static void Apply() => Run(Room22, true);

        private static void Run(Preset preset, bool apply) {
            var log = new StringBuilder($"[GroundCellFix] {preset.Title} " + (apply ? "(Apply, 씬 저장 안 함)\n" : "(Dry Run, 아무것도 바꾸지 않음)\n"));
            var scene = SceneManager.GetActiveScene();
            if (scene.name != preset.SceneName) {
                Fail(log, $"지금 열린 씬 '{scene.name}'이 대상 '{preset.SceneName}'이 아니다. 그 씬을 열고 실행할 것.");
                return;
            }

            var maps = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Tilemap>(true)).ToList();
            var ground = maps.FirstOrDefault(m => m.gameObject.name == GroundName);
            if (ground == null) {
                Fail(log, $"'{GroundName}' 타일맵이 없다.");
                return;
            }

            var warnings = 0;
            log.AppendLine($"씬: {scene.path}");

            // ---- 지울 칸 ----
            log.AppendLine("\n[지울 칸]");
            var toClear = new List<Vector3Int>();
            foreach (var cell in preset.Clear) {
                var tile = ground.GetTile(cell);
                if (tile == null) log.AppendLine($"  {Cell(cell)}: Ground 타일 없음 → 이미 비어 있음(건너뜀)");
                else {
                    toClear.Add(cell);
                    log.AppendLine($"  {Cell(cell)}: Ground 타일 '{tile.name}' → 지움");
                }

                warnings += ReportOthers(cell, maps, ground, scene, log, "    ");
            }

            // ---- 머리가 놓일 범위 ----
            log.AppendLine($"\n[머리 자리 x {preset.HeadTarget.xMin}~{preset.HeadTarget.xMax - 1}, y {preset.HeadTarget.yMin}~{preset.HeadTarget.yMax - 1}]");
            var clearSet = new HashSet<Vector3Int>(toClear);
            var targetIssues = 0;
            foreach (var p in preset.HeadTarget.allPositionsWithin) {
                var cell = new Vector3Int(p.x, p.y, 0);
                if (ground.HasTile(cell) && !clearSet.Contains(cell)) {
                    log.AppendLine($"  ⚠ {Cell(cell)}: Ground 타일이 남아 있다(지울 목록에 없음)");
                    targetIssues++;
                }

                if (preset.Clear.Contains(cell)) continue;   // 위에서 이미 보고
                targetIssues += ReportOthers(cell, maps, ground, scene, log, "  ");
            }

            if (targetIssues == 0) log.AppendLine("  ✓ 다른 타일·오브젝트 없음");
            warnings += targetIssues;

            if (!apply) {
                log.AppendLine($"\n요약: Ground 타일 {toClear.Count}칸 지우기, 경고 {warnings}개. 다음은 (Apply) → 피스톤 선택 → Set Selected Piston Direction/Up + Head To Floor.");
                if (warnings > 0) Debug.LogWarning(log.ToString()); else Debug.Log(log.ToString());
                return;
            }

            if (toClear.Count == 0) {
                log.AppendLine("\n지울 타일 없음.");
                Debug.Log(log.ToString());
                return;
            }

            if (!EditorUtility.DisplayDialog("Ground 칸 지우기", $"{scene.name}: Ground 타일 {toClear.Count}칸({string.Join(", ", toClear.Select(Cell))})을 지웁니다.\n" +
                                                            (warnings > 0 ? $"경고 {warnings}개가 있습니다(콘솔 Dry Run 참고).\n" : "") +
                                                            "Ctrl+Z 로 되돌릴 수 있고, 씬은 저장하지 않습니다.", "적용", "취소")) return;

            Undo.RecordObject(ground, "Clear Ground Cells");
            foreach (var cell in toClear) ground.SetTile(cell, null);
            EditorSceneManager.MarkSceneDirty(scene);
            log.AppendLine($"\n결과: Ground 타일 {toClear.Count}칸 지움. 씬은 저장하지 않았다(확인 후 Ctrl+S, 되돌리려면 Ctrl+Z).");
            Debug.Log(log.ToString());
        }

        // 그 칸에 걸친 다른 타일맵의 타일과 오브젝트(콜라이더·작은 렌더러·프리팹 루트 위치). 경고 수를 돌려준다.
        private static int ReportOthers(Vector3Int cell, List<Tilemap> maps, Tilemap ground, Scene scene, StringBuilder log, string indent) {
            var count = 0;
            foreach (var map in maps) {
                if (map == ground || !map.HasTile(cell)) continue;
                log.AppendLine($"{indent}⚠ {Cell(cell)}: 타일맵 '{map.name}'에도 타일 '{map.GetTile(cell).name}' (지우지 않음)");
                count++;
            }

            var area = new Bounds(new Vector3(cell.x + 0.5f, cell.y + 0.5f, 0f), new Vector3(0.98f, 0.98f, 1000f));
            var hits = new SortedSet<string>();
            var large = new SortedSet<string>();
            foreach (var root in scene.GetRootGameObjects()) {
                foreach (var c in root.GetComponentsInChildren<Collider2D>(true)) {
                    if (c is TilemapCollider2D || c is CompositeCollider2D || !Overlaps(c.bounds, area)) continue;
                    hits.Add(Describe(c.gameObject));
                }

                foreach (var r in root.GetComponentsInChildren<Renderer>(true)) {
                    if (r is TilemapRenderer || !Overlaps(r.bounds, area)) continue;
                    if (r.bounds.size.x > LargeObject || r.bounds.size.y > LargeObject) large.Add(Describe(r.gameObject));
                    else hits.Add(Describe(r.gameObject));
                }

                foreach (var t in root.GetComponentsInChildren<Transform>(true)) {
                    if (!PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject)) continue;
                    var p = t.position;
                    if (Mathf.FloorToInt(p.x) == cell.x && Mathf.FloorToInt(p.y) == cell.y) hits.Add(Describe(t.gameObject));
                }
            }

            foreach (var h in hits) {
                log.AppendLine($"{indent}⚠ {Cell(cell)}: 오브젝트 {h}");
                count++;
            }

            if (large.Count > 0) log.AppendLine($"{indent}  (큰 배경 렌더러 겹침, 무시: {string.Join(", ", large)})");
            return count;
        }

        private static bool Overlaps(Bounds a, Bounds b) =>
            a.min.x < b.max.x && a.max.x > b.min.x && a.min.y < b.max.y && a.max.y > b.min.y;

        private static string Describe(GameObject go) {
            var root = PrefabUtility.GetOutermostPrefabInstanceRoot(go);
            var owner = root != null ? root : go;
            return owner == go ? $"'{go.name}'" : $"'{owner.name}'/{go.name}";
        }

        private static string Cell(Vector3Int c) => $"({c.x},{c.y})";

        private static void Fail(StringBuilder log, string message) {
            log.AppendLine(message);
            Debug.LogError(log.ToString());
        }
    }
}

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using LDY.Flow.Core;
using LDY.StageImport.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace LDY.TilesEditor {
    /// <summary>
    /// LDY 소유 Imported/Stage2-*, Stage3-* 씬의 Stage1_Ground 칸을 그 월드의 지형 룰타일로 바꾼다 (Tilemap.SwapTile).
    /// 1스테이지 씬과 팀원 씬은 건드리지 않는다. 수동 실행 전용.
    ///
    /// 주의: OpenScene(Single)은 안 쓰는 에셋을 언로드한다. 룰타일을 씬 열기 전에 불러 두면 파괴된 객체가 되어
    /// SwapTile이 칸을 지운다. 그래서 씬마다 OpenScene 직후 다시 불러오고, 교체 후 칸 수를 검증한 뒤에만 저장한다.
    /// Dry Run도 같은 경로로 메모리에서 교체·검증만 하고 저장하지 않는다.
    /// </summary>
    public static class WorldGroundSwap {
        const string ImportedFolder = "Assets/LDY/Scenes/Imported";
        const string MenuApplySelected = "LDY/Tiles/Swap Ground By World (Apply Selected Scene)";
        static readonly Regex SceneName = new Regex(@"^Stage(\d+)-\d+_", RegexOptions.Compiled);
        static readonly int[] Worlds = { 2, 3 };

        readonly struct Target {
            public Target(string scenePath, int world) { ScenePath = scenePath; World = world; }
            public string ScenePath { get; }
            public int World { get; }
        }

        [MenuItem("LDY/Tiles/Swap Ground By World (Dry Run)")]
        public static void DryRun() => Run(FindTargets(), apply: false);

        [MenuItem("LDY/Tiles/Swap Ground By World (Apply)")]
        public static void Apply() => Run(FindTargets(), apply: true);

        // 프로젝트 창에서 대상 씬 하나를 선택하고 실행 → 그 씬만 교체.
        [MenuItem(MenuApplySelected)]
        public static void ApplySelected() {
            var t = SelectedTarget();
            if (t.HasValue) Run(new List<Target> { t.Value }, apply: true);
        }

        [MenuItem(MenuApplySelected, true)]
        static bool ApplySelectedValidate() => SelectedTarget().HasValue;

        static Target? SelectedTarget() {
            if (!(Selection.activeObject is SceneAsset)) return null;
            string path = AssetDatabase.GetAssetPath(Selection.activeObject);
            foreach (var t in FindTargets()) if (t.ScenePath == path) return t;
            return null;
        }

        static void Run(List<Target> targets, bool apply) {
            string fromPath = WorldGroundMap.PathFor(WorldGroundMap.FallbackWorld, out _);
            // 존재 확인만 한다. 여기서 불러온 객체는 씬을 열면 언로드될 수 있으므로 교체에 쓰지 않는다.
            if (AssetDatabase.LoadAssetAtPath<TileBase>(fromPath) == null) { Debug.LogError("[WorldGroundSwap] Stage1_Ground 없음: " + fromPath); return; }
            foreach (int w in targets.Select(t => t.World).Distinct()) {
                string path = WorldGroundMap.PathFor(w, out bool fellBack);
                if (fellBack || AssetDatabase.LoadAssetAtPath<TileBase>(path) == null) {
                    Debug.LogError($"[WorldGroundSwap] 월드 {w} 룰타일 없음: {path} → 'Create Stage Ground RuleTiles (2,3)' 먼저 실행");
                    return;
                }
            }

            if (targets.Count == 0) { Debug.Log("[WorldGroundSwap] 대상 씬 없음"); return; }

            if (apply && !EditorUtility.DisplayDialog("월드별 지형 교체",
                    "다음 LDY 씬의 Stage1_Ground 칸을 월드별 룰타일로 바꾸고, 검증을 통과한 씬만 저장합니다:\n\n" +
                    string.Join("\n", targets.Select(t => t.ScenePath)), "적용", "취소")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var report = new StringBuilder(apply ? "[WorldGroundSwap] Apply\n" : "[WorldGroundSwap] Dry Run (메모리에서 교체·검증만, 저장 안 함)\n");
            var failures = new List<string>();
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try {
                foreach (var t in targets) {
                    string line = ProcessScene(t, fromPath, apply, out string error);
                    report.AppendLine("  " + t.ScenePath + ": " + line);
                    if (error != null) {
                        failures.Add(t.ScenePath + " — " + error);
                        Debug.LogError($"[WorldGroundSwap] {t.ScenePath}: {error} → 저장 안 함");
                    }
                }
            } finally {
                // 저장하지 않은 메모리상 변경(Dry Run, 검증 실패)을 확실히 버린 뒤 원래 씬 구성으로 되돌린다.
                // (원래 열려 있던 씬과 같은 씬이 더럽혀진 채 남아 있으면 복원이 그 상태를 재사용할 수 있다.)
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                if (setup.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(setup);
            }

            report.AppendLine();
            if (failures.Count == 0) {
                report.AppendLine(apply ? "결과: 성공 (모든 씬 검증 통과)" : "결과: 모든 씬 검증 통과 (저장 안 함)");
            } else {
                report.AppendLine($"결과: 실패 {failures.Count}/{targets.Count}씬 (실패 씬은 저장 안 함)");
                foreach (var f in failures) report.AppendLine("  ✗ " + f);
            }

            AppendOthers(report, targets);
            if (failures.Count == 0) Debug.Log(report.ToString()); else Debug.LogError(report.ToString());
        }

        /// <summary>씬 하나를 열어 교체·검증하고, apply이며 통과했을 때만 저장한다. 실패면 error에 사유.</summary>
        static string ProcessScene(Target t, string fromPath, bool apply, out string error) {
            error = null;
            var scene = EditorSceneManager.OpenScene(t.ScenePath, OpenSceneMode.Single);

            // OpenScene 직후 다시 불러온다 (캐시 금지).
            string toPath = WorldGroundMap.PathFor(t.World, out _);
            var from = AssetDatabase.LoadAssetAtPath<TileBase>(fromPath);
            var to = AssetDatabase.LoadAssetAtPath<TileBase>(toPath);
            if (from == null) { error = "Stage1_Ground를 불러오지 못함: " + fromPath; return "실패 (from 로드 실패)"; }
            if (to == null) { error = $"Stage{t.World}_Ground를 불러오지 못함: {toPath}"; return "실패 (to 로드 실패)"; }

            var maps = Object.FindObjectsByType<Tilemap>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(tm => tm.gameObject.scene == scene).ToArray();
            int fromBefore = maps.Sum(tm => CountCells(tm, from));
            int toBefore = maps.Sum(tm => CountCells(tm, to));
            if (fromBefore == 0) return $"Stage1_Ground 0칸 → 변경 없음 (저장 안 함)";

            foreach (var tm in maps) if (CountCells(tm, from) > 0) tm.SwapTile(from, to);

            bool toAlive = to != null;
            int fromAfter = maps.Sum(tm => CountCells(tm, from));
            int toAfter = toAlive ? maps.Sum(tm => CountCells(tm, to)) : 0;
            var check = GroundSwapCheck.Verify(toAlive, fromBefore, toBefore, fromAfter, toAfter);
            string counts = $"Stage1_Ground {fromBefore}칸 → Stage{t.World}_Ground (교체 후 from {fromAfter}칸, to {toAfter}칸 / 기대 {toBefore + fromBefore}칸)";
            if (!check.Ok) { error = check.Error; return counts + " ✗ 검증 실패"; }

            if (!apply) return counts + " ✓ 검증 통과 (시뮬레이션)";
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) { error = "SaveScene 실패"; return counts + " ✗ 저장 실패"; }
            return counts + " ✓ 저장";
        }

        // tile이 null/파괴됐으면 빈 칸(GetTile=null)과 같게 비교되어 잘못 세므로 0으로 본다.
        static int CountCells(Tilemap tm, TileBase tile) {
            if (tile == null || !tm.ContainsTile(tile)) return 0;
            int n = 0;
            foreach (var c in tm.cellBounds.allPositionsWithin) if (tm.GetTile(c) == tile) n++;
            return n;
        }

        static List<Target> FindTargets() {
            var list = new List<Target>();
            foreach (string g in AssetDatabase.FindAssets("t:Scene", new[] { ImportedFolder })) {
                string path = AssetDatabase.GUIDToAssetPath(g);
                string file = Path.GetFileName(path);
                if (!StageGroundRules.IsLdy(path)) continue;
                int world;
                // 스테이지 개편: 파일 이름과 월드가 다른 씬(Stage1-5_1-5 = 새 1-5, Stage3-5_3-5 = 고아)은 흐름 id의 월드를 쓴다. 고아 씬은 건드리지 않는다.
                if (StageLinkRule.TryPinnedId(file, out string pinnedId)) {
                    if (!StageLinkRule.TryWorldOfId(pinnedId, out world)) continue;
                } else {
                    if (StageLinkRule.IsOrphan(file)) continue;
                    var m = SceneName.Match(file);
                    if (!m.Success) continue;
                    world = int.Parse(m.Groups[1].Value);
                }
                if (Worlds.Contains(world)) list.Add(new Target(path, world));
            }
            return list.OrderBy(t => t.ScenePath, System.StringComparer.Ordinal).ToList();
        }

        static void AppendOthers(StringBuilder report, List<Target> targets) {
            var done = new HashSet<string>(targets.Select(t => t.ScenePath));
            var users = StageGroundRules.FindUsers(StageGroundRules.Spec(1), "t:Scene");
            report.AppendLine("\n[팀원 씬 — 소유자 요청 필요 (이번엔 수정 안 함)]");
            foreach (var p in users.Where(p => !StageGroundRules.IsLdy(p))) report.AppendLine("  [" + StageGroundRules.Owner(p) + "] " + p);
            report.AppendLine("[LDY 씬이지만 이번 대상 아님]");
            foreach (var p in users.Where(p => StageGroundRules.IsLdy(p) && !done.Contains(p))) report.AppendLine("  " + p);
        }
    }
}

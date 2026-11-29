using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using LDY.StageImport.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace LDY.TilesEditor {
    /// <summary>
    /// LDY 소유 Imported/Stage2-*, Stage3-* 씬의 Stage1_Ground 칸을 그 월드의 지형 룰타일로 바꾼다 (Tilemap.SwapTile).
    /// 1스테이지 씬과 팀원 씬은 건드리지 않는다. 수동 실행 전용.
    /// </summary>
    public static class WorldGroundSwap {
        const string ImportedFolder = "Assets/LDY/Scenes/Imported";
        static readonly Regex SceneName = new Regex(@"^Stage(\d+)-\d+_", RegexOptions.Compiled);
        static readonly int[] Worlds = { 2, 3 };

        readonly struct Target {
            public Target(string scenePath, int world) { ScenePath = scenePath; World = world; }
            public string ScenePath { get; }
            public int World { get; }
        }

        [MenuItem("LDY/Tiles/Swap Ground By World (Dry Run)")]
        public static void DryRun() => Run(apply: false);

        [MenuItem("LDY/Tiles/Swap Ground By World (Apply)")]
        public static void Apply() => Run(apply: true);

        static void Run(bool apply) {
            var from = AssetDatabase.LoadAssetAtPath<TileBase>(WorldGroundMap.PathFor(WorldGroundMap.FallbackWorld, out _));
            if (from == null) { Debug.LogError("[WorldGroundSwap] Stage1_Ground 없음"); return; }

            var tiles = new Dictionary<int, TileBase>();
            foreach (int w in Worlds) {
                string path = WorldGroundMap.PathFor(w, out bool fellBack);
                var tile = fellBack ? null : AssetDatabase.LoadAssetAtPath<TileBase>(path);
                if (tile == null) { Debug.LogError($"[WorldGroundSwap] 월드 {w} 룰타일 없음: {path} → 'Create Stage Ground RuleTiles (2,3)' 먼저 실행"); return; }
                tiles[w] = tile;
            }

            var targets = FindTargets();
            if (targets.Count == 0) { Debug.Log("[WorldGroundSwap] 대상 씬 없음"); return; }

            if (apply && !EditorUtility.DisplayDialog("월드별 지형 교체",
                    "다음 LDY 씬의 Stage1_Ground 칸을 월드별 룰타일로 바꾸고, 바뀐 씬만 저장합니다:\n\n" +
                    string.Join("\n", targets.Select(t => t.ScenePath)), "적용", "취소")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var report = new StringBuilder(apply ? "[WorldGroundSwap] Apply\n" : "[WorldGroundSwap] Dry Run (저장 안 함)\n");
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try {
                foreach (var t in targets) {
                    var scene = EditorSceneManager.OpenScene(t.ScenePath, OpenSceneMode.Single);
                    int cells = 0;
                    foreach (var tm in Object.FindObjectsByType<Tilemap>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
                        if (tm.gameObject.scene != scene) continue;
                        cells += CountCells(tm, from);
                        if (apply) tm.SwapTile(from, tiles[t.World]);
                    }
                    if (apply && cells > 0) {
                        EditorSceneManager.MarkSceneDirty(scene);
                        EditorSceneManager.SaveScene(scene);
                    }
                    report.AppendLine($"  {t.ScenePath}: Stage1_Ground {cells}칸 → Stage{t.World}_Ground" +
                                      (apply ? (cells > 0 ? " (저장)" : " (변경 없음, 저장 안 함)") : ""));
                }
            } finally {
                if (setup.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(setup);
            }

            AppendOthers(report, targets);
            Debug.Log(report.ToString());
        }

        static int CountCells(Tilemap tm, TileBase tile) {
            if (!tm.ContainsTile(tile)) return 0;
            int n = 0;
            foreach (var c in tm.cellBounds.allPositionsWithin) if (tm.GetTile(c) == tile) n++;
            return n;
        }

        static List<Target> FindTargets() {
            var list = new List<Target>();
            foreach (string g in AssetDatabase.FindAssets("t:Scene", new[] { ImportedFolder })) {
                string path = AssetDatabase.GUIDToAssetPath(g);
                var m = SceneName.Match(Path.GetFileName(path));
                if (!m.Success || !StageGroundRules.IsLdy(path)) continue;
                int world = int.Parse(m.Groups[1].Value);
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

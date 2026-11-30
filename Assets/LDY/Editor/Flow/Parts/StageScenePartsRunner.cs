using System.Collections.Generic;
using System.Linq;
using LDY.Flow.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LDY.FlowEditor {
    // 한 월드의 Imported 씬(Stage{id}_*.unity)을 하나씩 열어 구성을 보고, Apply면 빠진 HUD·Wallpaper를 넣고 저장한다.
    // 카탈로그가 아니라 기획표(StagePlan)와 파일 이름으로 씬을 찾아서 Sync Stage Catalog 전에도 돌릴 수 있다.
    internal static class StageScenePartsRunner {
        public static void Run(int world, bool apply, FlowLog log) {
            if (EditorApplication.isPlayingOrWillChangePlaymode) {
                log.Warn("플레이 중에는 실행하지 않는다");
                return;
            }

            var targets = Targets(world, log);
            if (targets.Count == 0) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) {
                log.Warn("열린 씬 저장을 취소해서 멈춤");
                return;
            }

            var setup = EditorSceneManager.GetSceneManagerSetup();
            var changedScenes = 0;
            try {
                for (var i = 0; i < targets.Count; i++) {
                    var (id, path) = targets[i];
                    EditorUtility.DisplayProgressBar("Stage Scene Parts", path, (float)i / targets.Count);
                    var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                    var parts = StageScenePartsScanner.Scan(scene);
                    var fillable = parts.Fillable();
                    var manual = parts.ManualFixes(id);
                    log.Info($"{id} {path}: PlayerStart {Mark(parts.PlayerStart)}, Player {Mark(parts.Player)}, " +
                             $"Goal {parts.Goals}, StageRoot '{parts.RootId}', 카메라 {Mark(parts.Camera)}, " +
                             $"HUD {Mark(parts.Hud)}, Wallpaper {Mark(parts.Wallpaper)}");
                    if (manual.Count > 0) log.Warn($"{id}: 손으로 고칠 것 {string.Join(", ", manual)}");
                    if (fillable.Count == 0) continue;
                    if (!apply) {
                        log.Info($"  Dry Run: {string.Join(", ", fillable)} 넣을 예정");
                        continue;
                    }

                    var filled = fillable.Count(part => StageScenePartsFiller.Fill(scene, part, log));
                    if (filled == 0) continue;
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                    changedScenes++;
                }
            }
            finally {
                EditorUtility.ClearProgressBar();
                if (setup.Length > 0 && setup.All(s => !string.IsNullOrEmpty(s.path)))
                    EditorSceneManager.RestoreSceneManagerSetup(setup);
            }

            log.Info(apply ? $"적용: 씬 {changedScenes}개 저장" : "Dry Run: 씬을 저장하지 않았다 (Apply로 적용)");
        }

        private static List<(string Id, string Path)> Targets(int world, FlowLog log) {
            var imported = AssetDatabase.FindAssets("t:Scene", new[] { StageCatalogSync.ImportedFolder })
                .Select(AssetDatabase.GUIDToAssetPath).ToList();
            var targets = new List<(string, string)>();
            foreach (var plan in StagePlan.Entries.Where(e => e.World == world)) {
                var link = StageLinkRule.ForImported(plan.Id, imported);
                if (link.Ready) targets.Add((plan.Id, link.ScenePath));
                else log.Info($"{plan.Id}: 건너뜀 ({link.Reason})");
            }

            return targets;
        }

        private static string Mark(bool present) => present ? "O" : "X";
    }
}

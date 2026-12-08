using System.Collections.Generic;
using System.Linq;
using LDY.Flow.Core;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace LDY.FlowEditor {
    // StagePlan의 전체 월드 Imported 씬(Stage{id}_*.unity)을 순회하며 구성 점검,
    // Apply 시 Wallpaper·HUD·카메라 배경색 중 빠지거나 틀린 것만 보충
    // 보충 후 재검증 통과한 씬만 저장. 실패한 씬은 다시 열어서 변경 폐기
    // 카탈로그 대신 기획표 + 파일명으로 찾으니 Sync Stage Catalog 전에도 실행 가능
    internal static class StageScenePartsRunner {
        private readonly struct Target {
            public Target(int world, string id, string path) {
                World = world;
                Id = id;
                Path = path;
            }

            public int World { get; }
            public string Id { get; }
            public string Path { get; }
        }

        public static void Run(bool apply, FlowLog log) {
            if (EditorApplication.isPlayingOrWillChangePlaymode) {
                log.Warn("플레이 중에는 실행하지 않는다");
                return;
            }

            var targets = Targets(log);
            if (targets.Count == 0) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) {
                log.Warn("열린 씬 저장을 취소해서 멈춤");
                return;
            }

            var setup = EditorSceneManager.GetSceneManagerSetup();
            int saved = 0, planned = 0, failed = 0;
            try {
                for (var i = 0; i < targets.Count; i++) {
                    var target = targets[i];
                    EditorUtility.DisplayProgressBar("Stage Scene Parts", target.Path, (float)i / targets.Count);
                    var scene = EditorSceneManager.OpenScene(target.Path, OpenSceneMode.Single);
                    if (!StageSceneAssets.TryLoad(target.World, out var assets, out var missing)) {
                        log.Warn($"{target.Id}: 건너뜀 ({missing})");
                        failed++;
                        continue;
                    }

                    var parts = StageScenePartsScanner.Scan(scene, assets.WallpaperTop);
                    var fillable = parts.Fillable(target.World);
                    var manual = parts.ManualFixes(target.Id);
                    log.Info($"{target.Id} {target.Path}: PlayerStart {Mark(parts.PlayerStart)}, Player {Mark(parts.Player)}, " +
                             $"Goal {parts.Goals}, StageRoot '{parts.RootId}', 카메라 {Mark(parts.Camera)}, " +
                             $"HUD {parts.Huds}, Wallpaper {parts.WallpaperText}, " +
                             $"바탕 띠 FitScreen {Mark(parts.PatternFitScreen)}, 카메라 배경색 {Mark(parts.CameraColorMatches)}");
                    if (manual.Count > 0) log.Warn($"{target.Id}: 손으로 고칠 것 {string.Join(", ", manual)}");
                    if (fillable.Count == 0) continue;
                    planned++;
                    if (!apply) {
                        log.Info($"  Dry Run: {string.Join(", ", fillable)} 채울 예정");
                        continue;
                    }

                    var filled = fillable.Count(part => StageScenePartsFiller.Fill(scene, part, assets, log));
                    var problems = StageScenePartsScanner.Scan(scene, assets.WallpaperTop).Problems(target.World);
                    if (problems.Count > 0) {
                        log.Warn($"{target.Id}: 검증 실패, 저장 안 함 ({string.Join(", ", problems)})");
                        if (filled > 0) EditorSceneManager.OpenScene(target.Path, OpenSceneMode.Single);
                        failed++;
                        continue;
                    }

                    if (filled == 0) continue;
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                    saved++;
                }
            }
            finally {
                EditorUtility.ClearProgressBar();
                if (setup.Length > 0 && setup.All(s => !string.IsNullOrEmpty(s.path)))
                    EditorSceneManager.RestoreSceneManagerSetup(setup);
            }

            log.Info(apply
                ? $"적용: 씬 {targets.Count}개 중 {saved}개 저장, 실패 {failed}개"
                : $"Dry Run: 씬 {targets.Count}개 중 {planned}개에 채울 것 있음, 건너뜀 {failed}개 (저장 안 함, Apply로 적용)");
        }

        private static List<Target> Targets(FlowLog log) {
            var imported = AssetDatabase.FindAssets("t:Scene", new[] { StageCatalogSync.ImportedFolder })
                .Select(AssetDatabase.GUIDToAssetPath).ToList();
            var targets = new List<Target>();
            foreach (var plan in StagePlan.Entries) {
                var link = StageLinkRule.ForImported(plan.Id, imported);
                if (link.Ready) targets.Add(new Target(plan.World, plan.Id, link.ScenePath));
                else log.Info($"{plan.Id}: 건너뜀 ({link.Reason})");
            }

            return targets;
        }

        private static string Mark(bool present) => present ? "O" : "X";
    }
}

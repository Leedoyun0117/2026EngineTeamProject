using System.Collections.Generic;
using System.Linq;
using LDY.Flow;
using LDY.Flow.Core;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace LDY.FlowEditor {
    // 스테이지 개편으로 씬 파일 이름과 id가 어긋난 씬(새 1-5 = Stage1-5_1-5 등)의 StageRoot id를 카탈로그 id에 맞춘다.
    // 연결 규칙(StageLinkRule)으로 id -> 씬을 찾고, 그 씬의 StageRoot 하나의 stageId만 바꾼다. 다른 것은 건드리지 않는다.
    // 씬 YAML을 직접 고치지 않고 SerializedObject로 바꾼 뒤 저장한다. Dry Run은 저장하지 않는다.
    internal static class StageRootIdFix {
        [MenuItem("LDY/Flow/Fix StageRoot Ids (Dry Run)", priority = 9)]
        private static void DryRun() => Menu(false);

        [MenuItem("LDY/Flow/Fix StageRoot Ids (Apply)", priority = 10)]
        private static void Apply() => Menu(true);

        private static void Menu(bool apply) {
            var log = new FlowLog($"[Flow] Fix StageRoot Ids ({(apply ? "Apply" : "Dry Run")})");
            Run(apply, log);
            log.Print();
        }

        private static void Run(bool apply, FlowLog log) {
            if (EditorApplication.isPlayingOrWillChangePlaymode) {
                log.Warn("플레이 중에는 실행하지 않는다");
                return;
            }

            var imported = AssetDatabase.FindAssets("t:Scene", new[] { StageCatalogSync.ImportedFolder })
                .Select(AssetDatabase.GUIDToAssetPath).ToList();
            var targets = new List<(string id, string path)>();
            foreach (var plan in StagePlan.Entries) {
                var link = StageLinkRule.ForImported(plan.Id, imported);
                if (link.Ready) targets.Add((plan.Id, link.ScenePath));
            }

            if (apply && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) {
                log.Warn("열린 씬 저장을 취소해서 멈춤");
                return;
            }

            var setup = EditorSceneManager.GetSceneManagerSetup();
            int fixedCount = 0, wrong = 0;
            try {
                foreach (var (id, path) in targets) {
                    var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                    var roots = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<StageRoot>(true)).ToList();
                    if (roots.Count != 1) {
                        log.Warn($"{id} {path}: StageRoot {roots.Count}개 (1개여야 함), 건너뜀");
                        continue;
                    }

                    if (roots[0].StageId == id) {
                        log.Info($"{id}: StageRoot id 이미 맞음");
                        continue;
                    }

                    wrong++;
                    log.Info($"{id} {path}: StageRoot id '{roots[0].StageId}' -> '{id}'{(apply ? "" : "  [변경 예정]")}");
                    if (!apply) continue;
                    var so = new SerializedObject(roots[0]);
                    so.FindProperty("stageId").stringValue = id;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                    fixedCount++;
                }
            }
            finally {
                if (setup.Length > 0 && setup.All(s => !string.IsNullOrEmpty(s.path)))
                    EditorSceneManager.RestoreSceneManagerSetup(setup);
            }

            log.Info(apply ? $"적용: 어긋난 {wrong}개 중 {fixedCount}개 저장" : $"Dry Run: 어긋난 {wrong}개 (Apply로 적용)");
        }
    }
}

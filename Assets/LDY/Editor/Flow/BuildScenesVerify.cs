using System.Collections.Generic;
using System.IO;
using System.Linq;
using LDY.Flow;
using LDY.Flow.Core;
using UnityEditor;

namespace LDY.FlowEditor {
    // 카탈로그 칸(튜토리얼·숨김 제외)의 연결 씬이 Build Settings에 켜져 있는지 검사. Apply는 빠진 것만 추가/활성화
    // 연결 씬은 StageLinkRule.ForImported(Sync Stage Catalog와 같은 규칙)로 계산. 1-5·2-5·3-5 고정 매핑도 동일
    // 제거는 안 함: 고아 씬(IsOrphan)·파일 없는 항목은 로그만. 씬·카탈로그 파일 수정 없음
    internal static class BuildScenesVerify {
        [MenuItem("LDY/Build/Verify Build Scenes (Dry Run)", priority = 0)]
        private static void DryRun() => Run(false);

        [MenuItem("LDY/Build/Verify Build Scenes (Apply)", priority = 1)]
        private static void Apply() => Run(true);

        private static void Run(bool apply) {
            var log = new FlowLog($"[Build] Verify Build Scenes ({(apply ? "Apply" : "Dry Run")})");
            try {
                Verify(AssetDatabase.LoadAssetAtPath<StageCatalog>(FlowPaths.Catalog), apply, log);
            }
            finally {
                log.Print();
            }
        }

        private static void Verify(StageCatalog catalog, bool apply, FlowLog log) {
            if (catalog == null) {
                log.Warn("카탈로그 없음 " + FlowPaths.Catalog);
                return;
            }

            if (EditorApplication.isPlayingOrWillChangePlaymode) {
                log.Warn("플레이 중에는 실행하지 않는다");
                return;
            }

            var imported = AssetDatabase.FindAssets("t:Scene", new[] { StageCatalogSync.ImportedFolder })
                .Select(AssetDatabase.GUIDToAssetPath).ToList();

            // 타이틀 → 선택 화면 → 칸별 연결 씬(카탈로그 순서)
            var wanted = new List<(string Label, string Path)> {
                ("타이틀", FlowPaths.TitleScene),
                ("선택 화면", FlowPaths.SelectScene)
            };
            foreach (var entry in catalog.Entries) {
                if (entry.number == StageNaming.TutorialNumber || entry.IsHidden)
                    continue;

                var link = StageLinkRule.ForImported(entry.id, imported);
                var catalogState = $"카탈로그 {entry.state} {(string.IsNullOrEmpty(entry.scenePath) ? "(경로 없음)" : entry.scenePath)}";
                if (!link.Ready) {
                    log.Warn($"{entry.id}: 연결할 씬을 찾지 못함 ({link.Reason}). {catalogState}");
                    continue;
                }

                if (entry.scenePath != link.ScenePath || !entry.IsReady)
                    log.Warn($"{entry.id}: 카탈로그 값이 규칙과 다름. {catalogState} / 규칙 {link.ScenePath}. " +
                             "LDY/Flow/Sync Stage Catalog로 맞춰야 선택 화면에서 열린다");
                wanted.Add((entry.id, link.ScenePath));
            }

            var scenes = EditorBuildSettings.scenes.ToList();
            var changed = false;
            foreach (var (label, path) in wanted) {
                if (!File.Exists(path)) {
                    log.Warn($"{label}: 씬 파일 없음, 추가하지 않음 {path}");
                    continue;
                }

                var index = scenes.FindIndex(s => s.path == path);
                if (index >= 0 && scenes[index].enabled) {
                    log.Info($"OK {label}: {path}");
                    continue;
                }

                log.Info($"{(index < 0 ? "빠짐(추가)" : "꺼짐(켬)")} {label}: {path}");
                changed = true;
                if (index < 0) scenes.Add(new EditorBuildSettingsScene(path, true));
                else scenes[index] = new EditorBuildSettingsScene(path, true);
            }

            // 경고만: 켜진 고아 씬, 파일 없는 항목, 경로 중복
            foreach (var scene in scenes) {
                var file = Path.GetFileName(scene.path);
                if (scene.enabled && StageLinkRule.IsOrphan(file))
                    log.Info($"참고: 고아 씬이 켜져 있음(빼지 않음) {scene.path}");
                if (!File.Exists(scene.path))
                    log.Info($"정리 대상: 파일 없는 항목(자동으로 빼지 않음, {(scene.enabled ? "켜짐" : "꺼짐")}) {scene.path}. " +
                             "Build Settings 창에서 직접 지운다(예: 옛 Stage2-6_2-6)");
            }

            foreach (var group in scenes.GroupBy(s => s.path).Where(g => g.Count() > 1))
                log.Info($"참고: 같은 씬이 {group.Count()}번 들어 있음(빼지 않음) {group.Key}");

            if (!changed) {
                log.Info("빠진 씬 없음");
                return;
            }

            if (apply) {
                EditorBuildSettings.scenes = scenes.ToArray();
                log.Info("Build Settings에 반영함");
            }
            else {
                log.Info("Dry Run: 위 '빠짐/꺼짐' 항목을 Apply로 반영");
            }
        }
    }
}

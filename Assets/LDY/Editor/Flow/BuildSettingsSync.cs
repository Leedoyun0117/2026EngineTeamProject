using System.Collections.Generic;
using System.IO;
using System.Linq;
using LDY.Flow;
using UnityEditor;

namespace LDY.FlowEditor {
    // 순서: 타이틀, 선택 화면, Ready 씬(카탈로그 순 1-N, 2-N, 3-N), 기타 기존 씬
    // 기존 씬(JJBLevel·RopeTest 등)은 삭제 없이 체크 상태도 유지. 제거 후보는 로그만
    internal static class BuildSettingsSync {
        public static void Run(StageCatalog catalog, FlowLog log, bool apply = true) {
            var before = EditorBuildSettings.scenes.ToList();
            var wanted = new List<string> { FlowPaths.TitleScene, FlowPaths.SelectScene };
            if (catalog != null) wanted.AddRange(catalog.Entries.Where(e => e.IsReady).Select(e => e.scenePath));

            var result = new List<EditorBuildSettingsScene>();
            foreach (var path in wanted.Distinct()) {
                if (!File.Exists(path)) {
                    log.Warn("씬 파일 없음, 건너뜀: " + path);
                    continue;
                }

                var old = before.FirstOrDefault(s => s.path == path);
                if (old == null) log.Info("추가 " + path);
                else if (!old.enabled) log.Info("켬 " + path);
                result.Add(new EditorBuildSettingsScene(path, true));
            }

            var outside = before.Where(scene => result.All(r => r.path != scene.path)).ToList();

            // Imported 씬 중 어느 칸에도 안 붙은 고아(개편 후 남은 구 Stage1-5, 구 Stage3-5_3-5 등)는 빌드에서만 제외
            // Stage2-5_2-5는 지금 2-5 칸에 연결돼 있어 고아 아님(StageLinkRule)
            // 파일 삭제·이름 변경 없음
            var orphans = outside.Where(s => s.path.StartsWith(StageCatalogSync.ImportedFolder + "/")).ToList();
            foreach (var scene in orphans) {
                log.Info("고아 씬, Build Settings에서 뺌(파일은 그대로): " + scene.path);
                outside.Remove(scene);
            }

            foreach (var scene in outside) {
                result.Add(scene);
                log.Info("흐름 밖 항목, 그대로 둠: " + scene.path);
            }

            // 자동 제거 안 함, 판단은 사람이 하도록 후보만 출력
            if (outside.Count > 0)
                log.Info("Build Settings에서 뺄지 검토할 흐름 밖 씬(자동으로 빼지 않음): " +
                         string.Join(", ", outside.Select(s => Path.GetFileNameWithoutExtension(s.path))));

            var changed = !before.Select(s => s.path + s.enabled).SequenceEqual(result.Select(s => s.path + s.enabled));
            if (changed && apply) EditorBuildSettings.scenes = result.ToArray();
            for (var i = 0; i < result.Count; i++)
                log.Info($"{i}: {result[i].path}{(result[i].enabled ? "" : " (꺼짐)")}");
            if (!changed) log.Info("Build Settings 변경 없음");
            else log.Info(apply ? "Build Settings 갱신" : "Dry Run: 위 순서로 바뀔 예정 (Apply로 적용)");
        }

        public static bool Contains(string scenePath) =>
            EditorBuildSettings.scenes.Any(s => s.path == scenePath && s.enabled);

        public static void Add(string scenePath, FlowLog log) {
            if (EditorBuildSettings.scenes.Any(s => s.path == scenePath)) return;
            EditorBuildSettings.scenes = EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(scenePath, true)).ToArray();
            log.Info("Build Settings에 추가 " + scenePath);
        }
    }
}

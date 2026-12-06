using System.Collections.Generic;
using System.IO;
using System.Linq;
using LDY.Flow;
using UnityEditor;

namespace LDY.FlowEditor {
    // 순서: 타이틀, 선택 화면, 카탈로그 Ready 씬(카탈로그 순서 = 1-N, 2-N, 3-N), 그 밖에 원래 있던 씬.
    // 원래 씬(JJBLevel·RopeTest 등)은 지우지 않고 체크 상태도 유지한다. 뺄 후보는 로그에만 적는다.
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

            // Imported 폴더의 씬인데 어느 칸에도 연결되지 않은 고아 씬(스테이지 개편으로 남은 기존 1-5 Stage1-5, 옛 3-5 Stage3-5_3-5 등)은 빌드에서만 뺀다.
            // Stage2-5_2-5는 지금 2-5 칸에 연결되므로(StageLinkRule) 고아가 아니다.
            // 파일은 지우지도 이름을 바꾸지도 않는다.
            var orphans = outside.Where(s => s.path.StartsWith(StageCatalogSync.ImportedFolder + "/")).ToList();
            foreach (var scene in orphans) {
                log.Info("고아 씬, Build Settings에서 뺌(파일은 그대로): " + scene.path);
                outside.Remove(scene);
            }

            foreach (var scene in outside) {
                result.Add(scene);
                log.Info("흐름 밖 항목, 그대로 둠: " + scene.path);
            }

            // 빼지는 않는다. 사람이 판단하도록 후보만 보여 준다.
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

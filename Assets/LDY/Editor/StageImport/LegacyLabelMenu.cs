using System.Collections.Generic;
using System.IO;
using System.Linq;
using LDY.FlowEditor;
using LDY.StageImport;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LDY.StageImportEditor {
    // 11-28 이전 임포터가 만든 이름표는 TextMesh + MeshRenderer라 EditorOnly 태그여도 에디터 플레이 중 Game 뷰에 보인다.
    // Imported 씬의 그런 이름표를 지금 방식(StageLabel, Scene 뷰 기즈모 전용)으로 바꾼다. 글자·위치·태그는 그대로 둔다.
    internal static class LegacyLabelMenu {
        private const string Root = "LDY/Stage Import/";
        private const string SceneFolder = "Assets/LDY/Scenes/Imported";
        private const string EditorOnlyTag = "EditorOnly";

        [MenuItem(Root + "Convert Old Text Labels (Dry Run)", priority = 20)]
        private static void DryRun() {
            var log = new FlowLog("[Stage Import] Convert Old Text Labels (Dry Run)");
            var total = 0;
            foreach (var path in ScenePaths()) {
                var count = CountInText(path);
                if (count == 0) continue;
                total += count;
                log.Info($"{Path.GetFileNameWithoutExtension(path)}: TextMesh {count}개");
            }

            log.Info(total == 0 ? "바꿀 이름표 없음" : $"합계 {total}개. Apply로 StageLabel로 바꾼다");
            log.Print();
        }

        [MenuItem(Root + "Convert Old Text Labels (Apply)", priority = 21)]
        private static void Apply() {
            var targets = ScenePaths().Where(p => CountInText(p) > 0).ToList();
            var log = new FlowLog("[Stage Import] Convert Old Text Labels (Apply)");
            if (targets.Count == 0) {
                log.Info("바꿀 이름표 없음");
                log.Print();
                return;
            }

            if (!EditorUtility.DisplayDialog("Convert Old Text Labels",
                    $"Imported 씬 {targets.Count}개의 TextMesh 이름표를 StageLabel(Scene 뷰 전용)로 바꾸고 씬을 저장한다.",
                    "적용", "취소"))
                return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var restore = EditorSceneManager.GetActiveScene().path;
            foreach (var path in targets) {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var converted = 0;
                foreach (var mesh in Labels(scene)) {
                    if (PrefabUtility.IsPartOfPrefabInstance(mesh)) {
                        log.Warn($"{scene.name}/{mesh.name}: 프리팹 인스턴스 안이라 건너뜀");
                        continue;
                    }

                    Convert(mesh);
                    converted++;
                }

                if (converted == 0) continue;
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                log.Info($"{scene.name}: {converted}개 변환");
            }

            if (!string.IsNullOrEmpty(restore)) EditorSceneManager.OpenScene(restore, OpenSceneMode.Single);
            log.Print();
        }

        private static void Convert(TextMesh mesh) {
            var go = mesh.gameObject;
            var text = mesh.text;
            var renderer = go.GetComponent<MeshRenderer>();
            Object.DestroyImmediate(mesh);
            if (renderer != null) Object.DestroyImmediate(renderer);
            go.tag = EditorOnlyTag;
            var label = go.GetComponent<StageLabel>() ?? go.AddComponent<StageLabel>();
            label.SetText(text);
        }

        // 임포터가 붙인 이름표만: EditorOnly 태그가 달린 TextMesh.
        private static IEnumerable<TextMesh> Labels(UnityEngine.SceneManagement.Scene scene) =>
            scene.GetRootGameObjects()
                .SelectMany(r => r.GetComponentsInChildren<TextMesh>(true))
                .Where(m => m.CompareTag(EditorOnlyTag))
                .ToList();

        private static int CountInText(string path) {
            var text = File.ReadAllText(path);
            var count = 0;
            var index = 0;
            while ((index = text.IndexOf("\nTextMesh:", index, System.StringComparison.Ordinal)) >= 0) {
                count++;
                index += 10;
            }

            return count;
        }

        private static IEnumerable<string> ScenePaths() =>
            AssetDatabase.FindAssets("t:Scene", new[] { SceneFolder }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p);
    }
}

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using LDY.ObjectsCore;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LDY.ObjectsEditor {
    // Imported 씬에 놓인 팀원 원본 프리팹 인스턴스를 LDY Variant로 바꾼다. 같은 인스턴스의 Prefab 에셋만 교체하므로
    // 위치·회전·스케일·이름·링크 설정(오버라이드)과 다른 오브젝트의 참조가 그대로 남는다. LDY 씬만 다룬다.
    internal static class RebindImportedScenes {
        private const string Root = "LDY/Objects/";
        private const string SceneFolder = "Assets/LDY/Scenes/Imported";

        [MenuItem(Root + "Rebind Imported Scenes (Dry Run)", priority = 40)]
        private static void DryRun() {
            var map = Map();
            if (map == null) return;
            var sb = new StringBuilder("## Rebind Imported Scenes (Dry Run)\n\n");
            sb.AppendLine("교체 표(원본 → Variant):");
            foreach (var pair in map) sb.AppendLine($"- {pair.Key} → {pair.Value}");
            sb.AppendLine("\n| 씬 | 원본 프리팹 | PrefabInstance 수 |\n|---|---|---|");

            var total = 0;
            foreach (var scenePath in ScenePaths()) {
                var text = File.ReadAllText(scenePath);
                foreach (var pair in map) {
                    var guid = AssetDatabase.AssetPathToGUID(pair.Key);
                    var count = CountInstances(text, guid);
                    if (count == 0) continue;
                    total += count;
                    sb.AppendLine($"| {Path.GetFileNameWithoutExtension(scenePath)} | {pair.Key} | {count} |");
                }
            }

            sb.AppendLine($"\n합계 {total}개");
            ArtBindingMenu.Write(sb.ToString(), "art_rebind_dry_run.md");
        }

        [MenuItem(Root + "Rebind Imported Scenes (Apply)", priority = 41)]
        private static void Apply() {
            var map = Map();
            if (map == null) return;
            if (!EditorUtility.DisplayDialog("Rebind Imported Scenes", "Imported 씬 안의 원본 프리팹 인스턴스를 Variant로 교체하고 씬을 저장합니다.", "적용", "취소")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var restore = EditorSceneManager.GetActiveScene().path;
            var sb = new StringBuilder("## Rebind Imported Scenes (Apply)\n\n| 씬 | 교체 수 | 원본 → Variant |\n|---|---|---|\n");
            var total = 0;
            foreach (var scenePath in ScenePaths()) {
                var dependencies = AssetDatabase.GetDependencies(scenePath, false);
                if (!map.Keys.Any(k => dependencies.Contains(k))) continue;

                var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                var replaced = new List<string>();
                foreach (var go in AllObjects(scene)) {
                    if (go == null || !PrefabUtility.IsOutermostPrefabInstanceRoot(go)) continue;
                    var source = PrefabUtility.GetCorrespondingObjectFromSource(go);
                    var target = ArtBindingPlanner.RebindTarget(source != null ? AssetDatabase.GetAssetPath(source) : null, map, true);
                    if (target == null) continue;

                    var variant = AssetDatabase.LoadAssetAtPath<GameObject>(target);
                    PrefabUtility.ReplacePrefabAssetOfPrefabInstance(go, variant, InteractionMode.AutomatedAction);
                    replaced.Add(AssetDatabase.GetAssetPath(source) + " → " + target);
                }

                if (replaced.Count > 0) {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                    total += replaced.Count;
                    sb.AppendLine($"| {scene.name} | {replaced.Count} | {string.Join("; ", replaced.Distinct())} |");
                }
            }

            if (!string.IsNullOrEmpty(restore)) EditorSceneManager.OpenScene(restore, OpenSceneMode.Single);
            sb.AppendLine($"\n합계 {total}개 교체");
            ArtBindingMenu.Write(sb.ToString(), "art_rebind_apply.md");
        }

        private static Dictionary<string, string> Map() {
            var binding = ArtBindingRunner.Load();
            if (binding == null) {
                Debug.LogError($"[ArtBinding] {ArtBinding.AssetPath} 없음.");
                return null;
            }

            var map = ArtBindingRunner.OriginalToVariant(binding);
            if (map.Count == 0) Debug.Log("[ArtBinding] 교체할 Variant가 없습니다. Bind Art (Apply)를 먼저 실행하세요.");
            return map.Count == 0 ? null : map;
        }

        private static IEnumerable<string> ScenePaths() =>
            AssetDatabase.FindAssets("t:Scene", new[] { SceneFolder }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p);

        private static IEnumerable<GameObject> AllObjects(UnityEngine.SceneManagement.Scene scene) {
            var list = new List<GameObject>();
            foreach (var root in scene.GetRootGameObjects())
                list.AddRange(root.GetComponentsInChildren<Transform>(true).Select(t => t.gameObject));
            return list;
        }

        private static int CountInstances(string sceneText, string guid) {
            var needle = "m_SourcePrefab: {fileID: ";
            var count = 0;
            var index = 0;
            while ((index = sceneText.IndexOf(needle, index, System.StringComparison.Ordinal)) >= 0) {
                var end = sceneText.IndexOf('}', index);
                if (end > 0 && sceneText.Substring(index, end - index).Contains("guid: " + guid)) count++;
                index += needle.Length;
            }

            return count;
        }
    }
}

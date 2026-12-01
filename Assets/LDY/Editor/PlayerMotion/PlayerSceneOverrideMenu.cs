using System.Collections.Generic;
using System.Linq;
using System.Text;
using JJB.Script.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.Script.Editor {
    // 씬의 플레이어 프리팹 인스턴스에 남은 JJBPlayerMovement·JJBPlayerJump 값 오버라이드를 지워
    // PlayerMoveSettings 한 곳의 값을 쓰게 한다. 팀원 씬은 목록만 보여 준다.
    internal static class PlayerSceneOverrideMenu {
        private const string Root = "LDY/Player/Movement/3. Revert Scene Overrides/";
        private static readonly string[] OwnedPrefixes = { "Assets/LDY/", "Assets/Scenes/LDY_" };
        private static readonly HashSet<string> KeptPaths = new HashSet<string> { "settings", "m_Enabled" };

        [MenuItem(Root + "Dry Run")]
        private static void DryRun() => Run(false);

        [MenuItem(Root + "Apply")]
        private static void Apply() => Run(true);

        private static void Run(bool apply) {
            if (EditorApplication.isPlaying) {
                Debug.LogWarning("[PlayerMotion] 플레이 중에는 실행할 수 없음");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            var log = new StringBuilder($"[PlayerMotion] 씬 이동 값 오버라이드 {(apply ? "Apply" : "Dry Run")}\n");
            var found = 0;
            var removed = 0;
            foreach (var path in ScenePaths()) {
                var owned = OwnedPrefixes.Any(path.StartsWith);
                var scene = SceneManager.GetSceneByPath(path);
                var openedHere = !scene.isLoaded;
                if (openedHere)
                    scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

                try {
                    var changed = false;
                    foreach (var root in InstanceRoots(scene)) {
                        var mods = PrefabUtility.GetPropertyModifications(root);
                        if (mods == null)
                            continue;

                        var moving = mods.Where(IsMovementValue).ToList();
                        if (moving.Count == 0)
                            continue;

                        found += moving.Count;
                        log.AppendLine($"  {path} / {root.name} ({(owned ? "LDY" : "팀원 씬: 보고만")})");
                        foreach (var mod in moving)
                            log.AppendLine($"    {mod.target.GetType().Name}.{mod.propertyPath} = {mod.value}{(IsDead(mod) ? " (없는 필드)" : "")}");

                        if (!apply || !owned)
                            continue;

                        PrefabUtility.SetPropertyModifications(root, mods.Except(moving).ToArray());
                        removed += moving.Count;
                        changed = true;
                    }

                    if (changed) {
                        EditorSceneManager.MarkSceneDirty(scene);
                        EditorSceneManager.SaveScene(scene);
                    }
                }
                finally {
                    if (openedHere)
                        EditorSceneManager.CloseScene(scene, true);
                }
            }

            log.AppendLine(found == 0 ? "  남은 오버라이드 없음" : $"  찾음 {found}개, 지움 {removed}개");
            Debug.Log(log.ToString());
        }

        private static IEnumerable<string> ScenePaths() =>
            AssetDatabase.FindAssets("t:Scene", new[] { "Assets" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.EndsWith(".unity"))
                .OrderBy(p => p);

        private static IEnumerable<GameObject> InstanceRoots(Scene scene) =>
            scene.GetRootGameObjects()
                .SelectMany(go => go.GetComponentsInChildren<Transform>(true))
                .Select(t => t.gameObject)
                .Where(PrefabUtility.IsOutermostPrefabInstanceRoot)
                .Where(go => go.GetComponentInChildren<JJBPlayerMovement>(true) != null ||
                             go.GetComponentInChildren<JJBPlayerJump>(true) != null)
                .ToList();

        private static bool IsMovementValue(PropertyModification mod) =>
            (mod.target is JJBPlayerMovement || mod.target is JJBPlayerJump) && !KeptPaths.Contains(mod.propertyPath);

        private static bool IsDead(PropertyModification mod) =>
            new SerializedObject(mod.target).FindProperty(mod.propertyPath) == null;
    }
}

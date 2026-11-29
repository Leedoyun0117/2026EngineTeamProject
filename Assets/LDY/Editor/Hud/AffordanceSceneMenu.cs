using System.Collections.Generic;
using System.Linq;
using System.Text;
using JJB.Script.Player;
using JJB.Script.Player.Interface;
using LDY.Hud.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.Hud.HudEditor {
    // 열린 씬의 능력 대상(Object_HTY)·흡수 대상(IAbsorbable)에 AffordanceView를 자식으로 붙인다. LDY 씬만 고친다.
    internal static class AffordanceSceneMenu {
        private const string Root = "LDY/Objects/";
        private const string OwnSceneRoot = "Assets/LDY/";

        [MenuItem(Root + "Add Affordance To Open Scene (Dry Run)", priority = 20)]
        private static void DryRun() => Run(false);

        [MenuItem(Root + "Add Affordance To Open Scene (Apply)", priority = 21)]
        private static void Apply() => Run(true);

        private static void Run(bool apply) {
            var scene = SceneManager.GetActiveScene();
            var targets = Collect(scene, out var skipped);
            var sb = new StringBuilder($"## Add Affordance ({(apply ? "Apply" : "Dry Run")}) {scene.path}\n");
            var own = scene.path.StartsWith(OwnSceneRoot);
            if (apply && !own)
                sb.AppendLine("- LDY 씬이 아니라 고치지 않음. 목록만 보고.");

            var prefab = apply && own ? AffordanceBuilder.EnsurePrefab(new HudLog()) : null;
            var added = 0;
            foreach (var target in targets) {
                sb.AppendLine($"- {PathOf(target.Transform)}  능력={target.Ability}  흡수={target.Absorbable}");
                if (prefab == null)
                    continue;

                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, target.Transform);
                Undo.RegisterCreatedObjectUndo(instance, "Add Affordance");
                added++;
            }

            foreach (var line in skipped)
                sb.AppendLine("- 건너뜀: " + line);
            sb.AppendLine($"\n대상 {targets.Count}개" + (apply && own ? $", 추가 {added}개" : ""));
            if (added > 0) {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            EditorGUIUtility.systemCopyBuffer = sb.ToString();
            Debug.Log(sb.ToString());
        }

        private readonly struct Target {
            public Target(Transform transform, AbilityId ability, bool absorbable) {
                Transform = transform;
                Ability = ability;
                Absorbable = absorbable;
            }

            public Transform Transform { get; }
            public AbilityId Ability { get; }
            public bool Absorbable { get; }
        }

        private static List<Target> Collect(Scene scene, out List<string> skipped) {
            skipped = new List<string>();
            var byTransform = new Dictionary<Transform, Target>();
            foreach (var root in scene.GetRootGameObjects()) {
                foreach (var behaviour in root.GetComponentsInChildren<MonoBehaviour>(true)) {
                    if (behaviour == null || behaviour.GetComponentInParent<JJBPlayer>() != null)
                        continue;

                    var ability = behaviour is Object_HTY hty ? CanIfMap.Resolve(hty._myCan.ToString()) : AbilityId.None;
                    var absorbable = behaviour is IAbsorbable;
                    if (ability == AbilityId.None && !absorbable)
                        continue;

                    if (behaviour.GetComponentInChildren<AffordanceView>(true) != null) {
                        skipped.Add(PathOf(behaviour.transform) + " (이미 있음)");
                        continue;
                    }

                    var previous = byTransform.TryGetValue(behaviour.transform, out var old) ? old : default;
                    byTransform[behaviour.transform] = new Target(behaviour.transform,
                        ability != AbilityId.None ? ability : previous.Ability, absorbable || previous.Absorbable);
                }
            }

            return byTransform.Values.ToList();
        }

        private static string PathOf(Transform node) => node.parent == null ? node.name : PathOf(node.parent) + "/" + node.name;
    }
}

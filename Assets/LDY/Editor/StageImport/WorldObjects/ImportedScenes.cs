using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using LDY.Flow.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.StageImportEditor {
    internal readonly struct ImportedScene {
        public ImportedScene(string scenePath, int world) {
            ScenePath = scenePath;
            World = world;
        }

        public string ScenePath { get; }
        public int World { get; }
        public string FileName => Path.GetFileName(ScenePath);
    }

    // LDY Imported 씬 목록·인스턴스 찾기·열었다 되돌리기. 상자 Snap과 월드 오브젝트 Rebind가 같이 쓴다.
    internal static class ImportedScenes {
        public const string Folder = "Assets/LDY/Scenes/Imported";
        private static readonly Regex SceneName = new Regex(@"^Stage(\d+)-\d+_", RegexOptions.Compiled);

        public static List<ImportedScene> Find() {
            var list = new List<ImportedScene>();
            foreach (var g in AssetDatabase.FindAssets("t:Scene", new[] { Folder })) {
                var path = AssetDatabase.GUIDToAssetPath(g);
                if (!path.StartsWith("Assets/LDY/")) continue;
                var file = Path.GetFileName(path);
                // 스테이지 개편으로 파일 이름과 월드가 다른 씬(Stage1-5_1-5 = 새 1-5, Stage3-5_3-5 = 고아)은 흐름 id의 월드를 쓴다. 고아 씬은 건드리지 않는다.
                if (StageLinkRule.TryPinnedId(file, out var pinnedId) && StageLinkRule.TryWorldOfId(pinnedId, out var pinnedWorld)) {
                    list.Add(new ImportedScene(path, pinnedWorld));
                    continue;
                }

                if (StageLinkRule.IsOrphan(file)) continue;
                var m = SceneName.Match(file);
                if (!m.Success) continue;
                list.Add(new ImportedScene(path, int.Parse(m.Groups[1].Value)));
            }

            return list.OrderBy(t => t.ScenePath, StringComparer.Ordinal).ToList();
        }

        // 가장 바깥 프리팹 인스턴스 루트와 그 프리팹 경로.
        public static IEnumerable<(GameObject go, string path)> InstanceRoots(Scene scene) {
            foreach (var root in scene.GetRootGameObjects())
            foreach (var tr in root.GetComponentsInChildren<Transform>(true)) {
                var go = tr.gameObject;
                if (!PrefabUtility.IsOutermostPrefabInstanceRoot(go)) continue;
                yield return (go, PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go));
            }
        }

        // 다른 프리팹 안에 중첩된 인스턴스 중 경로가 맞는 것의 수(건드리지 않고 알리기만).
        public static int NestedInstances(Scene scene, Func<string, bool> match) {
            var n = 0;
            foreach (var root in scene.GetRootGameObjects())
            foreach (var tr in root.GetComponentsInChildren<Transform>(true)) {
                var go = tr.gameObject;
                if (!PrefabUtility.IsAnyPrefabInstanceRoot(go) || PrefabUtility.IsOutermostPrefabInstanceRoot(go)) continue;
                if (match(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go))) n++;
            }

            return n;
        }

        public static IEnumerable<GameObject> AllObjects(Scene scene) {
            foreach (var root in scene.GetRootGameObjects())
            foreach (var tr in root.GetComponentsInChildren<Transform>(true))
                yield return tr.gameObject;
        }

        // 씬마다 body를 돌리고, 끝나면 저장 안 한 메모리 변경(Dry Run, 검증 실패)을 버리고 원래 씬 구성으로 되돌린다.
        // 열려 있는 씬에 저장 안 한 변경이 있으면 먼저 묻고, 취소하면 false.
        public static bool ForEach(IEnumerable<ImportedScene> scenes, Action<ImportedScene, Scene> body) {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try {
                foreach (var t in scenes) body(t, EditorSceneManager.OpenScene(t.ScenePath, OpenSceneMode.Single));
            } finally {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                if (setup.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(setup);
            }

            return true;
        }

        public static bool Save(Scene scene) {
            EditorSceneManager.MarkSceneDirty(scene);
            return EditorSceneManager.SaveScene(scene);
        }
    }

    // 교체 전 transform. 교체 뒤 같은 자리·부모·순서인지 본다. 스케일은 기대값을 따로 받는다(Variant가 스케일을 1로 되돌리는 경우).
    internal readonly struct TransformSnapshot {
        public TransformSnapshot(GameObject go, Vector3 expectedScale) {
            Go = go;
            Parent = go.transform.parent;
            Sibling = go.transform.GetSiblingIndex();
            Position = go.transform.localPosition;
            Rotation = go.transform.localRotation;
            Scale = expectedScale;
        }

        public GameObject Go { get; }
        public Transform Parent { get; }
        public int Sibling { get; }
        public Vector3 Position { get; }
        public Quaternion Rotation { get; }
        public Vector3 Scale { get; }

        public bool Same(out string why) {
            why = null;
            if (Go == null) { why = "인스턴스가 다른 객체로 바뀜(참조 끊김 가능)"; return false; }
            var t = Go.transform;
            if (t.parent != Parent || t.GetSiblingIndex() != Sibling) why = "부모/순서 바뀜";
            else if (t.localPosition != Position) why = $"위치 바뀜 {Position} → {t.localPosition}";
            else if (t.localRotation != Rotation) why = "회전 바뀜";
            else if ((t.localScale - Scale).sqrMagnitude > 1e-8f) why = $"스케일 기대 {Scale}, 실제 {t.localScale}";
            if (why != null) why = Go.name + ": " + why;
            return why == null;
        }
    }
}

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LDY.StageFixTools {
    // 1-4 전용: BoxStage1_LDY 인스턴스를 플레이어 시작(2.5, 1) 바로 오른쪽 (3.5, 1.5)로 옮긴다.
    internal static class BoxStartTool {
        public const string BoxName = "BoxStage1_LDY";
        public static readonly Vector2 Target = new Vector2(3.5f, 1.5f);

        public static List<string> Run(bool apply) {
            var lines = new List<string>();
            var scene = StageFixScenes.Open(StageFixScenes.Stage14, out var openedHere);
            var boxes = new List<GameObject>();
            foreach (var root in scene.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name == BoxName && PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject))
                        boxes.Add(t.gameObject);

            if (boxes.Count == 0)
                lines.Add("중단: 1-4에서 " + BoxName + " 인스턴스를 못 찾음");

            foreach (var box in boxes) {
                var before = box.transform.position;
                lines.Add("- " + StageFixScenes.HierarchyPath(box.transform) + ": " + StageFixScenes.Pos(before) + " -> (" + Target.x + ", " + Target.y + ")");
                if (!apply)
                    continue;

                Undo.RecordObject(box.transform, "1-4 Box Start");
                box.transform.position = new Vector3(Target.x, Target.y, before.z);
                EditorSceneManager.MarkSceneDirty(scene);
            }

            if (apply && boxes.Count > 0)
                lines.Add("씬을 저장해야 반영된다(" + StageFixScenes.Stage14 + ").");
            if (!apply)
                StageFixScenes.CloseIfOpenedHere(scene, openedHere);
            return lines;
        }
    }
}

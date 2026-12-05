using System.Collections.Generic;
using LDY.StageFix;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.StageFixTools {
    // 1-4 전용: 위쪽 신호 벽 AAA(StopBlack_HTY)에 PermanentStopLatch를 붙여 "한 번 멈추면 영구 멈춤"으로 만든다.
    // Dry Run은 대상 경로와 붙일 컴포넌트만 출력. Apply는 Stage1-4만 열려 있을 때만 붙이고 씬을 dirty로 둔다(저장은 사용자).
    internal static class PermanentStopTool {
        public const string TargetName = "AAA";

        public static List<string> Run(bool apply) {
            var lines = new List<string>();
            if (EditorApplication.isPlayingOrWillChangePlaymode) {
                lines.Add("중단: Play 중에는 실행하지 않는다.");
                return lines;
            }

            Scene scene;
            var openedHere = false;
            if (apply) {
                if (!OnlyStage14Open(lines))
                    return lines;
                scene = SceneManager.GetActiveScene();
            } else {
                scene = StageFixScenes.Open(StageFixScenes.Stage14, out openedHere);
            }

            var candidates = Candidates(scene);
            if (candidates.Count != 1) {
                lines.Add("중단: 1-4에서 이름이 " + TargetName + "이고 StopBlack_HTY가 붙은 오브젝트가 " + candidates.Count + "개(1개여야 함).");
                foreach (var c in candidates)
                    lines.Add("  후보: " + StageFixScenes.HierarchyPath(c.transform));
                if (!apply)
                    StageFixScenes.CloseIfOpenedHere(scene, openedHere);
                return lines;
            }

            var target = candidates[0];
            var path = StageFixScenes.HierarchyPath(target.transform);
            var has = target.GetComponent<PermanentStopLatch>() != null;
            lines.Add("- 대상: " + path + " " + StageFixScenes.Pos(target.transform.position));
            lines.Add("- 붙일 컴포넌트: LDY.StageFix.PermanentStopLatch" + (has ? " (이미 붙어 있음, 변경 없음)" : ""));

            if (apply && !has) {
                Undo.AddComponent<PermanentStopLatch>(target);
                EditorSceneManager.MarkSceneDirty(scene);
                lines.Add("붙였다. 씬을 저장해야 반영된다(Ctrl+S, " + StageFixScenes.Stage14 + ").");
            }

            if (!apply)
                StageFixScenes.CloseIfOpenedHere(scene, openedHere);
            return lines;
        }

        // Apply는 Stage1-4가 활성 씬이고 다른 씬이 하나도 열려 있지 않을 때만.
        private static bool OnlyStage14Open(List<string> lines) {
            var active = SceneManager.GetActiveScene();
            if (active.path != StageFixScenes.Stage14) {
                lines.Add("중단: Stage1-4를 열고 다시 실행한다(지금 활성 씬: " + (string.IsNullOrEmpty(active.path) ? active.name : active.path) + ").");
                return false;
            }

            for (var i = 0; i < SceneManager.sceneCount; i++) {
                var other = SceneManager.GetSceneAt(i);
                if (other.path != StageFixScenes.Stage14) {
                    lines.Add("중단: 다른 씬이 함께 열려 있다(" + (string.IsNullOrEmpty(other.path) ? other.name : other.path) + "). Stage1-4만 열고 다시 실행한다.");
                    return false;
                }
            }

            return true;
        }

        private static List<GameObject> Candidates(Scene scene) {
            var result = new List<GameObject>();
            foreach (var wall in StageFixScenes.Find<StopBlack_HTY>(scene))
                if (wall.name == TargetName)
                    result.Add(wall.gameObject);
            return result;
        }
    }
}

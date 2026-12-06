using System.Collections.Generic;
using LDY.Flow;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace LDY.StageFixTools {
    // 3-5(Stage3-6_3-6.unity) 전용: 맵 수정(f76a5e6)으로 목표 그림(Stage1_GoalMusicFile)만 3칸 위로 올라가고
    // 클리어 판정(StageGoal의 1x1 트리거)은 바닥 아래 (1.5, 12.5)에 남았다. 그림의 자식 트리거는 StageGoal에 전달되지 않아
    // 보이는 목표에 닿아도 클리어되지 않는다. StageGoal을 그림 자리로 옮기고 그림의 로컬 위치를 0으로 둔다(그림의 월드 위치는 그대로).
    // 열려 있는 씬만 고치고 dirty 표시만 한다. 저장은 사용자가 한다.
    internal static class Stage35GoalTool {
        public const string ScenePath = "Assets/LDY/Scenes/Imported/Stage3-6_3-6.unity";
        private const string ArtName = "Stage1_GoalMusicFile";
        private static readonly Vector2 ExpectedGoal = new Vector2(1.5f, 12.5f);
        private static readonly Vector2 ExpectedArtLocal = new Vector2(0f, 3f);
        private static readonly string[] SolidMaps = { "Ground", "Platform", "Hazard" };

        public static List<string> Run(bool apply) {
            var lines = new List<string>();
            if (!TryGetOpenScene(out var scene)) {
                lines.Add("중단: 3-5 씬이 열려 있지 않음(" + ScenePath + "). 씬을 열고 다시 실행한다.");
                return lines;
            }

            var goals = StageFixScenes.Find<StageGoal>(scene);
            if (goals.Length != 1) {
                lines.Add("중단: StageGoal이 " + goals.Length + "개. 1개여야 한다.");
                return lines;
            }

            var goal = goals[0].transform;
            Transform art = null;
            foreach (Transform child in goal)
                if (child.name == ArtName)
                    art = child;
            if (art == null) {
                lines.Add("중단: StageGoal 아래에 " + ArtName + "이 없음.");
                return lines;
            }

            var goalPos = goal.position;
            var artLocal = art.localPosition;
            var artWorld = art.position;
            lines.Add("현재 StageGoal(클리어 트리거) " + StageFixScenes.Pos(goalPos) + ", " + ArtName + " 로컬 " +
                      StageFixScenes.Pos(artLocal) + " = 월드 " + StageFixScenes.Pos(artWorld));
            AddTileReport(lines, scene, "옛 트리거 칸", goalPos);
            AddTileReport(lines, scene, "그림 칸", artWorld);
            AddTileReport(lines, scene, "그림 아래 칸", artWorld + Vector3.down);

            if (Near(artLocal, Vector2.zero)) {
                lines.Add("이미 맞음: 트리거와 그림이 같은 자리. 바꿀 것 없음.");
                return lines;
            }

            if (!Near(goalPos, ExpectedGoal) || !Near(artLocal, ExpectedArtLocal)) {
                lines.Add("중단: 예상한 상태(트리거 (1.5, 12.5), 그림 로컬 (0, 3))와 다르다. 맵이 또 바뀌었을 수 있으니 손으로 확인한다.");
                return lines;
            }

            if (HasSolidTile(scene, artWorld)) {
                lines.Add("중단: 그림 칸이 타일로 막혀 있다. 트리거를 옮겨도 닿을 수 없다.");
                return lines;
            }

            var target = new Vector3(artWorld.x, artWorld.y, goalPos.z);
            lines.Add("- StageGoal: " + StageFixScenes.Pos(goalPos) + " -> " + StageFixScenes.Pos(target));
            lines.Add("- " + ArtName + " 로컬: " + StageFixScenes.Pos(artLocal) + " -> (0, 0) (월드 " +
                      StageFixScenes.Pos(artWorld) + " 그대로)");
            if (!apply) return lines;

            Undo.RecordObject(goal, "3-5 Goal Fix");
            Undo.RecordObject(art, "3-5 Goal Fix");
            goal.position = target;
            art.localPosition = new Vector3(0f, 0f, artLocal.z);
            PrefabUtility.RecordPrefabInstancePropertyModifications(art);
            EditorSceneManager.MarkSceneDirty(scene);
            lines.Add("적용함: 결과 StageGoal " + StageFixScenes.Pos(goal.position) + ", 그림 월드 " + StageFixScenes.Pos(art.position));
            lines.Add("씬은 dirty 표시만 했다. 저장해야 반영된다(" + ScenePath + ").");
            return lines;
        }

        private static bool TryGetOpenScene(out Scene scene) {
            for (var i = 0; i < SceneManager.sceneCount; i++) {
                var loaded = SceneManager.GetSceneAt(i);
                if (loaded.path == ScenePath && loaded.isLoaded) {
                    scene = loaded;
                    return true;
                }
            }

            scene = default;
            return false;
        }

        private static bool Near(Vector3 a, Vector2 b) => Mathf.Abs(a.x - b.x) < 0.01f && Mathf.Abs(a.y - b.y) < 0.01f;

        private static bool HasSolidTile(Scene scene, Vector3 world) {
            foreach (var map in StageFixScenes.Find<Tilemap>(scene))
                if (System.Array.IndexOf(SolidMaps, map.name) >= 0 && map.HasTile(map.WorldToCell(world)))
                    return true;
            return false;
        }

        private static void AddTileReport(List<string> lines, Scene scene, string label, Vector3 world) {
            var hits = new List<string>();
            foreach (var map in StageFixScenes.Find<Tilemap>(scene))
                if (System.Array.IndexOf(SolidMaps, map.name) >= 0 && map.HasTile(map.WorldToCell(world)))
                    hits.Add(map.name);
            lines.Add("  " + label + " " + StageFixScenes.Pos(world) + ": " + (hits.Count == 0 ? "비어 있음" : "타일 " + string.Join(", ", hits)));
        }
    }
}

using System.Linq;
using LDY.BackgroundEditor;
using LDY.Flow;
using LDY.Flow.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.FlowEditor {
    // 읽기 전용. HudRoot는 Assembly-CSharp 소속이라 타입 이름이나 프리팹 출처로 찾음
    internal static class StageScenePartsScanner {
        private const string PlayerStartName = "PlayerStart";
        private const string HudTypeName = "HudRoot";

        public static StageSceneParts Scan(Scene scene, Color32 wallpaperTop) {
            var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                .Select(t => t.gameObject).ToList();
            var root = all.Select(go => go.GetComponent<StageRoot>()).FirstOrDefault(r => r != null);
            var camera = MainCamera(scene);
            var wallpapers = WallpaperSceneState.Instances(scene);
            return new StageSceneParts(
                all.Any(go => go.name == PlayerStartName),
                all.Any(go => go.CompareTag(PlayerMatch.DefaultTag)),
                all.Count(go => go.GetComponent<StageGoal>() != null),
                root != null ? root.StageId : "",
                camera != null,
                HudCount(scene),
                wallpapers.Select(w => w.World).ToList(),
                wallpapers.All(w => w.PatternFitScreen),
                camera != null && SameColor(camera.backgroundColor, wallpaperTop));
        }

        public static Camera MainCamera(Scene scene) {
            var cameras = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Camera>(true)).ToList();
            return cameras.FirstOrDefault(c => c.CompareTag("MainCamera")) ?? cameras.FirstOrDefault();
        }

        public static bool SameColor(Color a, Color32 b) {
            var c = (Color32)a;
            return c.r == b.r && c.g == b.g && c.b == b.b && c.a == b.a;
        }

        private static int HudCount(Scene scene) =>
            scene.GetRootGameObjects().Count(go =>
                PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go) == FlowPaths.HudPrefab ||
                go.GetComponentsInChildren<MonoBehaviour>(true).Any(b => b != null && b.GetType().Name == HudTypeName));
    }
}

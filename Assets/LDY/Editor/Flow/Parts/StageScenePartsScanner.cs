using System.Linq;
using LDY.BackgroundEditor;
using LDY.Flow;
using LDY.Flow.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.FlowEditor {
    // 씬을 읽기만 한다. HUD 타입(HudRoot)은 Assembly-CSharp라 타입 이름이나 프리팹 출처로 찾는다.
    internal static class StageScenePartsScanner {
        private const string PlayerStartName = "PlayerStart";
        private const string HudTypeName = "HudRoot";

        public static StageSceneParts Scan(Scene scene) {
            var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                .Select(t => t.gameObject).ToList();
            var root = all.Select(go => go.GetComponent<StageRoot>()).FirstOrDefault(r => r != null);
            return new StageSceneParts(
                all.Any(go => go.name == PlayerStartName),
                all.Any(go => go.CompareTag(PlayerMatch.DefaultTag)),
                all.Count(go => go.GetComponent<StageGoal>() != null),
                root != null ? root.StageId : "",
                all.Any(go => go.GetComponent<Camera>() != null),
                HasHud(scene),
                WallpaperPlacement.HasWallpaper(scene));
        }

        private static bool HasHud(Scene scene) =>
            scene.GetRootGameObjects().Any(go =>
                PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go) == FlowPaths.HudPrefab ||
                go.GetComponentsInChildren<MonoBehaviour>(true).Any(b => b != null && b.GetType().Name == HudTypeName));
    }
}

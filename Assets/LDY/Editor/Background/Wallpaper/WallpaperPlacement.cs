using System.Linq;
using LDY.Background;
using LDY.Background.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.BackgroundEditor {
    public static class WallpaperPlacement {
        public static GameObject PrefabForWorld(int world) =>
            AssetDatabase.LoadAssetAtPath<GameObject>(WallpaperPaths.Prefab(world));

        public static GameObject PrefabForStage(string stageId) =>
            BackgroundWorld.TryFromStageId(stageId, out var world) ? PrefabForWorld(world) : null;

        public static bool HasWallpaper(Scene scene) =>
            scene.GetRootGameObjects().Any(go => go.GetComponentInChildren<WallpaperParallax>(true) != null);

        public static PlacementResult AddTo(Scene scene, GameObject prefab) {
            if (prefab == null) return PlacementResult.NoPrefab;
            if (HasWallpaper(scene)) return PlacementResult.AlreadyPresent;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            Undo.RegisterCreatedObjectUndo(instance, "Add Stage Wallpaper");
            // 배치 직후 현재 카메라에 맞춰 둔다. 저장된 값 = 다음에 열 때 계산값이라 열기만 해서는 dirty 되지 않는다.
            var parallax = instance.GetComponent<WallpaperParallax>();
            if (parallax != null) parallax.Refresh();
            return PlacementResult.Added;
        }
    }
}

using System.Collections.Generic;
using System.IO;
using System.Linq;
using LDY.Background;
using LDY.Background.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.BackgroundEditor {
    // World 0 = 월드 불명
    public readonly struct WallpaperInstance {
        public WallpaperInstance(GameObject root, int world, bool patternFitScreen) {
            Root = root;
            World = world;
            PatternFitScreen = patternFitScreen;
        }

        public GameObject Root { get; }
        public int World { get; }
        public bool PatternFitScreen { get; }
    }

    // 에셋은 매번 새로 로드(캐시 없음)
    public static class WallpaperSceneState {
        private const string VerticalField = "vertical";

        public static List<WallpaperInstance> Instances(Scene scene) =>
            scene.GetRootGameObjects()
                .SelectMany(r => r.GetComponentsInChildren<WallpaperParallax>(true))
                .Select(p => new WallpaperInstance(p.gameObject, WorldOf(p.gameObject), IsFitScreen(PatternLayer(p))))
                .ToList();

        // 프리팹 출처(Stage{n}_Wallpaper.prefab) 우선, 없으면 오브젝트 이름(Stage{n}_...)으로 판별
        public static int WorldOf(GameObject go) {
            var path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go);
            foreach (var world in WallpaperPaths.Worlds)
                if (path == WallpaperPaths.Prefab(world))
                    return world;
            return BackgroundWorld.TryFromAssetName(go.name, out var named) ? named : 0;
        }

        // 씬 오버라이드가 있으면 프리팹 값으로 되돌리고, 그래도 아니면 직접 수정
        public static bool EnsurePatternFitScreen(GameObject root) {
            var parallax = root != null ? root.GetComponent<WallpaperParallax>() : null;
            var layer = parallax != null ? PatternLayer(parallax) : null;
            if (layer == null) return false;
            if (IsFitScreen(layer)) return true;

            if (PrefabUtility.IsPartOfPrefabInstance(layer)) {
                var property = new SerializedObject(layer).FindProperty(VerticalField);
                if (property != null && property.prefabOverride)
                    PrefabUtility.RevertPropertyOverride(property, InteractionMode.UserAction);
            }

            if (!IsFitScreen(layer)) {
                Undo.RecordObject(layer, "Wallpaper Pattern Fit Screen");
                layer.ConfigureVertical(WallpaperLayer.VerticalMode.FitScreen);
                PrefabUtility.RecordPrefabInstancePropertyModifications(layer);
            }

            parallax.Refresh();
            return IsFitScreen(layer);
        }

        // w{n}_pattern.png 맨 윗줄 왼쪽 픽셀. Read/Write 설정과 무관하게 파일에서 직접 읽음
        public static bool TryTopColor(int world, out Color32 color) {
            color = default;
            var path = WallpaperPaths.PatternTexture(world);
            if (!File.Exists(path)) return false;
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try {
                if (!texture.LoadImage(File.ReadAllBytes(path))) return false;
                color = texture.GetPixel(0, texture.height - 1);
                return true;
            }
            finally {
                Object.DestroyImmediate(texture);
            }
        }

        private static WallpaperLayer PatternLayer(WallpaperParallax parallax) {
            var child = parallax.transform.Find(WallpaperPrefabBuilder.PatternName);
            return child != null ? child.GetComponent<WallpaperLayer>() : null;
        }

        private static bool IsFitScreen(WallpaperLayer layer) =>
            layer != null && layer.Vertical == WallpaperLayer.VerticalMode.FitScreen;
    }
}

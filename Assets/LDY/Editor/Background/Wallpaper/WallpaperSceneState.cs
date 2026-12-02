using System.Collections.Generic;
using System.IO;
using System.Linq;
using LDY.Background;
using LDY.Background.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.BackgroundEditor {
    // 씬에 놓인 Wallpaper 하나. World 0 = 어느 월드 것인지 모름.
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

    // 씬의 Wallpaper 상태 읽기와 월드 바탕 띠 색. 에셋은 부를 때마다 새로 읽는다(캐시 없음).
    public static class WallpaperSceneState {
        private const string VerticalField = "vertical";

        public static List<WallpaperInstance> Instances(Scene scene) =>
            scene.GetRootGameObjects()
                .SelectMany(r => r.GetComponentsInChildren<WallpaperParallax>(true))
                .Select(p => new WallpaperInstance(p.gameObject, WorldOf(p.gameObject), IsFitScreen(PatternLayer(p))))
                .ToList();

        // 프리팹 출처(Stage{n}_Wallpaper.prefab) → 없으면 오브젝트 이름(Stage{n}_...)에서 월드 번호를 읽는다.
        public static int WorldOf(GameObject go) {
            var path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go);
            foreach (var world in WallpaperPaths.Worlds)
                if (path == WallpaperPaths.Prefab(world))
                    return world;
            return BackgroundWorld.TryFromAssetName(go.name, out var named) ? named : 0;
        }

        // 바탕 띠(Pattern) 층을 FitScreen으로. 씬 오버라이드가 있으면 프리팹 값으로 되돌리고, 그래도 아니면 직접 바꾼다.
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

        // w{n}_pattern.png 맨 위 줄 왼쪽 픽셀. 임포트 설정(Read/Write)과 상관없이 파일에서 바로 읽는다.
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

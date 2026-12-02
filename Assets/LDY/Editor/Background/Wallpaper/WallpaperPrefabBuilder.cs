using System.IO;
using LDY.Background;
using UnityEditor;
using UnityEngine;

namespace LDY.BackgroundEditor {
    // Stage{n}_Wallpaper 프리팹. 없는 부분만 만든다.
    // 이미 있는 층의 p·배율·정렬·스프라이트는 다시 돌려도 덮어쓰지 않는다.
    internal sealed class WallpaperPrefabBuilder {
        public const string PatternName = "Pattern";
        public const string FloatName = "Float";
        public const float PatternParallax = 0.95f;
        public const float FloatParallax = 0.7f;
        private const float PreviewOrtho = 5f;
        private const float PreviewAspect = 16f / 9f;

        private readonly struct LayerSpec {
            public readonly string Name;
            public readonly string TexturePath;
            public readonly int Order;
            public readonly float Parallax;
            public readonly WallpaperLayer.VerticalMode Vertical;

            public LayerSpec(string name, string texturePath, int order, float parallax, WallpaperLayer.VerticalMode vertical) {
                Name = name;
                TexturePath = texturePath;
                Order = order;
                Parallax = parallax;
                Vertical = vertical;
            }
        }

        // 이미 있는 프리팹의 바탕 띠(Pattern) 층만 세로 화면 고정으로 바꾼다. 다른 값은 건드리지 않는다.
        public void ApplyPatternFitScreen(BackgroundBuildLog log) {
            foreach (var world in WallpaperPaths.Worlds) {
                var path = WallpaperPaths.Prefab(world);
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) {
                    log.Warn($"{path}: 프리팹 없음 (Build Wallpapers 먼저)");
                    continue;
                }

                var root = PrefabUtility.LoadPrefabContents(path);
                try {
                    var child = root.transform.Find(PatternName);
                    var layer = child != null ? child.GetComponent<WallpaperLayer>() : null;
                    if (layer == null) {
                        log.Warn($"{path}: {PatternName} 층 없음");
                        continue;
                    }

                    if (layer.Vertical == WallpaperLayer.VerticalMode.FitScreen) {
                        log.Info($"{path}: 이미 세로 고정");
                        continue;
                    }

                    layer.ConfigureVertical(WallpaperLayer.VerticalMode.FitScreen);
                    var parallax = root.GetComponent<WallpaperParallax>();
                    if (parallax != null) PreviewLayout(parallax);
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    log.Info($"{path}: {PatternName} 세로 화면 고정으로 바꿈");
                }
                finally {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
        }

        public void BuildAll(BackgroundBuildLog log) {
            foreach (var world in WallpaperPaths.Worlds) Build(world, log);
        }

        private static void Build(int world, BackgroundBuildLog log) {
            var path = WallpaperPaths.Prefab(world);
            BackgroundAssetFolders.Ensure(Path.GetDirectoryName(path));
            var created = AssetDatabase.LoadAssetAtPath<GameObject>(path) == null;
            var root = created ? new GameObject(Path.GetFileNameWithoutExtension(path)) : PrefabUtility.LoadPrefabContents(path);
            try {
                var specs = new[] {
                    new LayerSpec(PatternName, WallpaperPaths.PatternTexture(world), BackgroundSorting.WallpaperPattern, PatternParallax,
                        WallpaperLayer.VerticalMode.FitScreen),
                    new LayerSpec(FloatName, WallpaperPaths.FloatTexture(world), BackgroundSorting.WallpaperFloat, FloatParallax,
                        WallpaperLayer.VerticalMode.Repeat)
                };
                var added = 0;
                var layers = new WallpaperLayer[specs.Length];
                for (var i = 0; i < specs.Length; i++) layers[i] = EnsureLayer(root.transform, specs[i], log, ref added);

                var parallax = root.GetComponent<WallpaperParallax>();
                if (parallax == null) {
                    parallax = root.AddComponent<WallpaperParallax>();
                    parallax.Configure(WallpaperParallax.DefaultScale, layers);
                    added++;
                }
                else if (HasMissingLayer(parallax.Layers)) {
                    parallax.Configure(parallax.Scale, layers);
                    log.Info($"{path}: 비어 있던 층 연결 채움");
                }

                if (created) PreviewLayout(parallax);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                log.Info($"{(created ? "만듦" : "보강")} {path} (새 요소 {added})");
            }
            finally {
                if (created) Object.DestroyImmediate(root);
                else PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static WallpaperLayer EnsureLayer(Transform root, LayerSpec spec, BackgroundBuildLog log, ref int added) {
            var child = root.Find(spec.Name);
            if (child == null) {
                child = new GameObject(spec.Name).transform;
                child.SetParent(root, false);
                added++;
            }

            var renderer = child.GetComponent<SpriteRenderer>();
            if (renderer == null) {
                renderer = child.gameObject.AddComponent<SpriteRenderer>();
                renderer.sortingLayerName = BackgroundSorting.LayerName;
                renderer.sortingOrder = spec.Order;
                renderer.drawMode = SpriteDrawMode.Tiled;
                renderer.tileMode = SpriteTileMode.Continuous;
                added++;
            }

            if (renderer.sprite == null) {
                renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spec.TexturePath);
                if (renderer.sprite == null) log.Warn($"{spec.Name}: 스프라이트 없음 {spec.TexturePath} (Import 먼저)");
            }

            var layer = child.GetComponent<WallpaperLayer>();
            if (layer == null) {
                layer = child.gameObject.AddComponent<WallpaperLayer>();
                layer.Configure(spec.Parallax);
                layer.ConfigureVertical(spec.Vertical);
                added++;
            }

            return layer;
        }

        private static bool HasMissingLayer(WallpaperLayer[] layers) {
            if (layers == null || layers.Length == 0) return true;
            foreach (var layer in layers)
                if (layer == null)
                    return true;
            return false;
        }

        // 프리팹 파일 자체에서도 보이도록 원점 카메라(ortho 5, 16:9) 기준 크기로 한 번 맞춘다.
        private static void PreviewLayout(WallpaperParallax parallax) {
            foreach (var layer in parallax.Layers)
                if (layer != null)
                    layer.Follow(Vector2.zero, PreviewOrtho, PreviewAspect, parallax.Scale);
        }
    }
}

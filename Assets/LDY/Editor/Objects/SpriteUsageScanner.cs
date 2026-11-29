using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace LDY.ObjectsEditor {
    internal enum UsageClass {
        Ok,
        Fixable,
        ScaleCompensated,
        NotSimpleDraw,
        TooLargeAtTarget,
        NoTexture
    }

    internal sealed class SpriteUsage {
        public string Scenes;
        public string PrefabPath;
        public string Renderer;
        public string TexturePath;
        public float Ppu;
        public Vector2 Scale;
        public SpriteDrawMode Mode;
        public Vector2 Cells;
        public Vector2 CellsAt40;
        public UsageClass Class;

        public string PrefabOwner => ObjectOwner.Of(PrefabPath);
        public string TextureOwner => ObjectOwner.Of(TexturePath);
    }

    internal static class ObjectOwner {
        public static string Of(string path) {
            if (string.IsNullOrEmpty(path)) return "-";
            if (!path.StartsWith("Assets/")) return "Package";
            var parts = path.Split('/');
            return parts.Length > 1 ? parts[1] : "Assets";
        }

        public static bool IsLdy(string path) => Of(path) == "LDY";
    }

    // Imported 씬이 직접 참조하는 프리팹의 SpriteRenderer를 읽기만 한다. 씬·프리팹은 열거나 고치지 않는다.
    internal static class SpriteUsageScanner {
        public const string SceneFolder = "Assets/LDY/Scenes/Imported";
        public const float CellPixels = 40f;
        private const float LargeCells = 4f;
        private static readonly string[] SkipPrefix = { "Assets/LDY/Prefab/Background/", "Assets/LDY/Prefab/UI/" };

        public static List<SpriteUsage> Scan() {
            var sceneByPrefab = new Dictionary<string, SortedSet<string>>();
            foreach (var guid in AssetDatabase.FindAssets("t:Scene", new[] { SceneFolder })) {
                var scenePath = AssetDatabase.GUIDToAssetPath(guid);
                var sceneName = Path.GetFileNameWithoutExtension(scenePath);
                foreach (var dependency in AssetDatabase.GetDependencies(scenePath, false)) {
                    if (!dependency.EndsWith(".prefab") || SkipPrefix.Any(dependency.StartsWith) || dependency.Contains("Player"))
                        continue;
                    if (!sceneByPrefab.TryGetValue(dependency, out var set))
                        sceneByPrefab[dependency] = set = new SortedSet<string>();
                    set.Add(sceneName);
                }
            }

            var rows = new List<SpriteUsage>();
            foreach (var pair in sceneByPrefab.OrderBy(p => p.Key)) {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(pair.Key);
                if (prefab == null)
                    continue;

                foreach (var renderer in prefab.GetComponentsInChildren<SpriteRenderer>(true))
                    rows.Add(Describe(pair.Key, string.Join(",", pair.Value), prefab.transform, renderer));
            }

            return rows;
        }

        private static SpriteUsage Describe(string prefabPath, string scenes, Transform root, SpriteRenderer renderer) {
            var sprite = renderer.sprite;
            var texturePath = sprite != null ? AssetDatabase.GetAssetPath(sprite.texture) : null;
            var scale = (Vector2)renderer.transform.lossyScale;
            var usage = new SpriteUsage {
                Scenes = scenes,
                PrefabPath = prefabPath,
                Renderer = renderer.transform == root ? "(root)" : renderer.transform.name,
                TexturePath = texturePath,
                Ppu = sprite != null ? sprite.pixelsPerUnit : 0f,
                Scale = scale,
                Mode = renderer.drawMode
            };

            if (sprite == null) {
                usage.Class = UsageClass.NoTexture;
                return usage;
            }

            var abs = new Vector2(Mathf.Abs(scale.x), Mathf.Abs(scale.y));
            var pixels = sprite.rect.size;
            usage.CellsAt40 = renderer.drawMode == SpriteDrawMode.Simple
                ? new Vector2(pixels.x / CellPixels * abs.x, pixels.y / CellPixels * abs.y)
                : Vector2.Scale(renderer.size, abs);
            usage.Cells = renderer.drawMode == SpriteDrawMode.Simple
                ? new Vector2(pixels.x / usage.Ppu * abs.x, pixels.y / usage.Ppu * abs.y)
                : Vector2.Scale(renderer.size, abs);
            usage.Class = Classify(usage, abs);
            return usage;
        }

        private static UsageClass Classify(SpriteUsage usage, Vector2 abs) {
            if (Mathf.Approximately(usage.Ppu, CellPixels)) return UsageClass.Ok;
            if (!Mathf.Approximately(abs.x, 1f) || !Mathf.Approximately(abs.y, 1f)) return UsageClass.ScaleCompensated;
            if (usage.Mode != SpriteDrawMode.Simple) return UsageClass.NotSimpleDraw;
            if (usage.CellsAt40.x > LargeCells || usage.CellsAt40.y > LargeCells) return UsageClass.TooLargeAtTarget;
            return UsageClass.Fixable;
        }
    }
}

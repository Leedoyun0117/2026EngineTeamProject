using System.Collections.Generic;
using System.Linq;
using LDY.ObjectsCore;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LDY.ObjectsEditor {
    internal sealed class ArtRow {
        public ArtBinding.Entry Entry;
        public string PrefabPath;
        public string SpritePath;
        public float Ppu;
        public CurrentSprite Current;
        public ArtBindingDecision Decision;
        public string VariantPath;
        public List<string> MapEntries = new List<string>();

        public string Owner => ArtBindingPlanner.OwnerOf(PrefabPath);
    }

    // ArtBinding 표를 읽어 계획을 세우고(순수 규칙은 ArtBindingPlanner), 에디터 API로만 적용한다.
    internal static class ArtBindingRunner {
        public const string CustomMapPath = "Assets/LDY/Data/StageImport/CustomBlockMap.asset";
        private const string DefaultSquareGuid = "311925a002f4447b3a28927169b83ea6";
        private const string PlaceholderSquare = "Assets/LDY/Sprites/Square.png";

        public static ArtBinding Load() => AssetDatabase.LoadAssetAtPath<ArtBinding>(ArtBinding.AssetPath);

        public static List<ArtRow> BuildPlan(ArtBinding binding) {
            var approved = new HashSet<string>(binding.OwnerApproved.Where(p => p != null).Select(AssetDatabase.GetAssetPath));
            var rows = new List<ArtRow>();
            foreach (var entry in binding.Entries) {
                if (entry.prefab == null) continue;
                var path = AssetDatabase.GetAssetPath(entry.prefab);
                var renderer = FindRenderer(entry.prefab, entry.rendererPath);
                var variant = ArtBindingPlanner.VariantPath(path);
                var row = new ArtRow {
                    Entry = entry,
                    PrefabPath = path,
                    SpritePath = entry.sprite != null ? AssetDatabase.GetAssetPath(entry.sprite) : null,
                    Ppu = entry.sprite != null ? entry.sprite.pixelsPerUnit : 0f,
                    Current = Classify(renderer, entry.sprite),
                    VariantPath = variant
                };
                row.Decision = ArtBindingPlanner.Decide(new ArtBindingInput(path, renderer != null, entry.sprite != null,
                    row.Current, row.Ppu, approved.Contains(path), AssetDatabase.LoadAssetAtPath<GameObject>(variant) != null));
                if (row.Decision.Action == ArtAction.CreateVariant) row.MapEntries = MapEntriesPointingAt(entry.prefab);
                rows.Add(row);
            }

            return rows;
        }

        public static void Apply(List<ArtRow> rows) {
            var created = new Dictionary<GameObject, GameObject>();
            foreach (var row in rows) {
                if (row.Decision.Action == ArtAction.ModifyOriginal) {
                    Paint(row.PrefabPath, row.Entry);
                }
                else if (row.Decision.Action == ArtAction.CreateVariant) {
                    var variant = CreateVariant(row.Entry.prefab, row.VariantPath);
                    if (variant == null) continue;
                    Paint(row.VariantPath, row.Entry);
                    created[row.Entry.prefab] = AssetDatabase.LoadAssetAtPath<GameObject>(row.VariantPath);
                }
            }

            if (created.Count > 0) RepointCustomMap(created);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        // 원본→Variant 경로 표. 디스크에 Variant가 있고 ArtBinding에 든 팀원 프리팹만.
        public static Dictionary<string, string> OriginalToVariant(ArtBinding binding) {
            var map = new Dictionary<string, string>();
            foreach (var entry in binding.Entries) {
                if (entry.prefab == null) continue;
                var path = AssetDatabase.GetAssetPath(entry.prefab);
                if (ArtBindingPlanner.IsLdy(path) || binding.OwnerApproved.Contains(entry.prefab)) continue;
                var variant = ArtBindingPlanner.VariantPath(path);
                if (AssetDatabase.LoadAssetAtPath<GameObject>(variant) != null) map[path] = variant;
            }

            return map;
        }

        private static SpriteRenderer FindRenderer(GameObject root, string rendererPath) {
            var target = string.IsNullOrEmpty(rendererPath) ? root.transform : root.transform.Find(rendererPath);
            return target != null ? target.GetComponent<SpriteRenderer>() : null;
        }

        private static CurrentSprite Classify(SpriteRenderer renderer, Sprite target) {
            if (renderer == null || renderer.sprite == null) return CurrentSprite.Missing;
            if (renderer.sprite == target) return CurrentSprite.SameAsTarget;
            var path = AssetDatabase.GetAssetPath(renderer.sprite);
            return AssetDatabase.AssetPathToGUID(path) == DefaultSquareGuid || path == PlaceholderSquare
                ? CurrentSprite.DefaultSquare
                : CurrentSprite.Other;
        }

        // 스프라이트와 (조건이 맞으면) 콜라이더만 바꾼다. 다른 컴포넌트·값은 건드리지 않는다.
        private static void Paint(string path, ArtBinding.Entry entry) {
            var root = PrefabUtility.LoadPrefabContents(path);
            try {
                var renderer = FindRenderer(root, entry.rendererPath);
                if (renderer == null) return;

                var old = renderer.sprite != null ? (Vector2)renderer.sprite.bounds.size : new Vector2(-1f, -1f);
                renderer.sprite = entry.sprite;
                if (entry.nineSlice) renderer.drawMode = SpriteDrawMode.Sliced;

                var box = renderer.GetComponent<BoxCollider2D>();
                if (box != null && ArtBindingPlanner.ShouldFitCollider(entry.fitCollider, box.size.x, box.size.y, old.x, old.y)) {
                    var bounds = entry.sprite.bounds;
                    box.size = entry.nineSlice ? renderer.size : (Vector2)bounds.size;
                    box.offset = bounds.center;
                }

                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static GameObject CreateVariant(GameObject original, string variantPath) {
            EnsureFolder(ArtBindingPlanner.VariantFolder);
            var scene = EditorSceneManager.NewPreviewScene();
            try {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(original, scene);
                return PrefabUtility.SaveAsPrefabAsset(instance, variantPath);
            }
            finally {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static void EnsureFolder(string folder) {
            if (AssetDatabase.IsValidFolder(folder)) return;
            var parent = folder.Substring(0, folder.LastIndexOf('/'));
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folder.Substring(folder.LastIndexOf('/') + 1));
        }

        private static List<string> MapEntriesPointingAt(GameObject original) {
            var result = new List<string>();
            var map = AssetDatabase.LoadAssetAtPath<ScriptableObject>(CustomMapPath);
            if (map == null) return result;

            var entries = new SerializedObject(map).FindProperty("entries");
            for (var i = 0; i < entries.arraySize; i++) {
                var item = entries.GetArrayElementAtIndex(i);
                if (item.FindPropertyRelative("prefab").objectReferenceValue != original) continue;
                var name = item.FindPropertyRelative("name").stringValue;
                result.Add(item.FindPropertyRelative("locked").boolValue ? name + " (locked: 건너뜀)" : name);
            }

            return result;
        }

        // CustomBlockMap에서 원본을 가리키던 항목을 Variant로 바꾼다. locked 항목은 건드리지 않는다.
        private static void RepointCustomMap(Dictionary<GameObject, GameObject> originalToVariant) {
            var map = AssetDatabase.LoadAssetAtPath<ScriptableObject>(CustomMapPath);
            if (map == null) return;

            var serialized = new SerializedObject(map);
            var entries = serialized.FindProperty("entries");
            for (var i = 0; i < entries.arraySize; i++) {
                var item = entries.GetArrayElementAtIndex(i);
                if (item.FindPropertyRelative("locked").boolValue) continue;
                var prefab = item.FindPropertyRelative("prefab");
                if (prefab.objectReferenceValue is GameObject current && originalToVariant.TryGetValue(current, out var variant))
                    prefab.objectReferenceValue = variant;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(map);
        }
    }
}

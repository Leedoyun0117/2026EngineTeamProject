using System;
using LDY.FlowEditor;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LDY.StageImportEditor {
    // 1-5 스위치용 LDY 프리팹(Assets/LDY/Prefab/Objects/LockSwitch_LDY.prefab)을 코드로 만든다. HES Switch 프리팹은 읽기만 한다.
    // 스크립트는 Assembly-CSharp라 이름으로 찾는다(RopePrefab과 같은 방식). 있으면 사람이 고쳤을 수 있어 그대로 둔다.
    internal static class LockSwitchPrefab {
        public const string Path = "Assets/LDY/Prefab/Objects/LockSwitch_LDY.prefab";
        private const string Folder = "Assets/LDY/Prefab/Objects";
        private const string ArtSource = "Assets/HES/prefab/Switch.prefab"; // 임시 그림: 기존 스위치 스프라이트(W1 스위치 그림 필요)
        private const string ComponentType = "LDY.LockSwitch.HorizontalLockSwitch";
        private const string ObjectLayer = "Object";

        [MenuItem("LDY/Objects/Create Lock Switch Prefab", priority = 55)]
        private static void Menu() {
            var log = new FlowLog("[Objects] Create Lock Switch Prefab");
            var made = Ensure(log);
            log.Info(made != null ? $"프리팹 {Path}" : "만들지 못함");
            log.Print();
        }

        public static GameObject Ensure(FlowLog log) {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(Path);
            if (existing != null) return existing;

            var type = FindType(ComponentType);
            if (type == null) {
                log.Warn("HorizontalLockSwitch 스크립트를 찾지 못해 LockSwitch 프리팹을 만들지 않음(스위치는 HES Switch로 놓임)");
                return null;
            }

            FlowPaths.EnsureFolder(Folder);
            var root = EditorUtility.CreateGameObjectWithHideFlags("LockSwitch_LDY", HideFlags.HideAndDontSave);
            try {
                var layer = LayerMask.NameToLayer(ObjectLayer);
                if (layer >= 0) root.layer = layer;

                var renderer = root.AddComponent<SpriteRenderer>();
                var art = AssetDatabase.LoadAssetAtPath<GameObject>(ArtSource);
                var artRenderer = art != null ? art.GetComponent<SpriteRenderer>() : null;
                var w1Art = LoadFrame0(); // W1 전용 그림(lockswitch_w1.aseprite)이 있으면 그것을 쓴다
                if (artRenderer != null) {
                    renderer.sprite = w1Art != null ? w1Art : artRenderer.sprite;
                    renderer.sharedMaterial = artRenderer.sharedMaterial;
                    renderer.sortingLayerID = artRenderer.sortingLayerID;
                    renderer.sortingOrder = artRenderer.sortingOrder;
                }

                var box = root.AddComponent<BoxCollider2D>();
                box.isTrigger = true;
                box.size = renderer.sprite != null ? (Vector2)renderer.sprite.bounds.size : Vector2.one;
                box.offset = renderer.sprite != null ? (Vector2)renderer.sprite.bounds.center : Vector2.zero; // 피벗이 아래 가운데인 그림

                var component = root.AddComponent(type);
                var so = new SerializedObject(component);
                so.FindProperty("body").objectReferenceValue = renderer;
                so.ApplyModifiedPropertiesWithoutUndo();

                root.hideFlags = HideFlags.None;
                var saved = PrefabUtility.SaveAsPrefabAsset(root, Path);
                log.Info($"LockSwitch 프리팹 만듦 {Path} (그림은 HES Switch 스프라이트 임시 사용 — W1 스위치 그림 필요)");
                return saved;
            }
            finally {
                Object.DestroyImmediate(root);
            }
        }

        public const string ArtPath = "Assets/LDY/Sprites/stage1_music_objects/lockswitch_w1.aseprite";

        private static Sprite LoadFrame0() {
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(ArtPath))
                if (asset is Sprite sprite && sprite.name == "Frame_0") return sprite;
            return null;
        }

        private static Type FindType(string fullName) {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies()) {
                var type = assembly.GetType(fullName);
                if (type != null) return type;
            }

            return null;
        }
    }
}

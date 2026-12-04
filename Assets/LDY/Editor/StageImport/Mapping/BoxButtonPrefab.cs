using System;
using LDY.FlowEditor;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LDY.StageImportEditor {
    // 1-5 "버튼"용 LDY 프리팹(Assets/LDY/Prefab/Objects/BoxOnlyButton_LDY.prefab)을 코드로 만든다. Main NormalButton 프리팹은 읽기만 한다
    // (그림·재질·정렬·트리거 사각형만 복사하고 NormalButton·ButtonParent 스크립트는 붙이지 않는다).
    // 스크립트(LDY.BoxButton.BoxOnlyButton)는 Assembly-CSharp라 이름으로 찾는다(LockSwitchPrefab과 같은 방식). 있으면 사람이 고쳤을 수 있어 그대로 둔다.
    internal static class BoxButtonPrefab {
        public const string Path = "Assets/LDY/Prefab/Objects/BoxOnlyButton_LDY.prefab";
        private const string Folder = "Assets/LDY/Prefab/Objects";
        private const string ArtSource = "Assets/Main/02.Prefabs/Obj/NormalButton.prefab"; // w1.button 그림이 든 원본
        private const string ComponentType = "LDY.BoxButton.BoxOnlyButton";

        [MenuItem("LDY/Objects/Create Box Only Button Prefab", priority = 56)]
        private static void Menu() {
            var log = new FlowLog("[Objects] Create Box Only Button Prefab");
            var made = Ensure(log);
            log.Info(made != null ? $"프리팹 {Path}" : "만들지 못함");
            log.Print();
        }

        public static GameObject Ensure(FlowLog log) {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(Path);
            if (existing != null) return existing;

            var type = FindType(ComponentType);
            if (type == null) {
                log.Warn("BoxOnlyButton 스크립트를 찾지 못해 상자 전용 버튼 프리팹을 만들지 않음(버튼은 NormalButton으로 놓임)");
                return null;
            }

            var art = AssetDatabase.LoadAssetAtPath<GameObject>(ArtSource);
            var artRenderer = art != null ? art.GetComponent<SpriteRenderer>() : null;
            var artCollider = art != null ? art.GetComponent<BoxCollider2D>() : null;
            if (artRenderer == null || artCollider == null) {
                log.Warn($"{ArtSource}에서 그림·트리거를 읽지 못해 상자 전용 버튼 프리팹을 만들지 않음");
                return null;
            }

            FlowPaths.EnsureFolder(Folder);
            var root = EditorUtility.CreateGameObjectWithHideFlags("BoxOnlyButton_LDY", HideFlags.HideAndDontSave);
            try {
                root.layer = art.layer;

                var renderer = root.AddComponent<SpriteRenderer>();
                renderer.sprite = artRenderer.sprite;
                renderer.sharedMaterial = artRenderer.sharedMaterial;
                renderer.sortingLayerID = artRenderer.sortingLayerID;
                renderer.sortingOrder = artRenderer.sortingOrder;

                var box = root.AddComponent<BoxCollider2D>();
                box.isTrigger = true;
                box.offset = artCollider.offset;
                box.size = artCollider.size;

                var component = root.AddComponent(type);
                var so = new SerializedObject(component);
                var latch = so.FindProperty("latch");
                if (latch != null) latch.boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();

                root.hideFlags = HideFlags.None;
                var saved = PrefabUtility.SaveAsPrefabAsset(root, Path);
                log.Info($"상자 전용 버튼 프리팹 만듦 {Path} (그림·트리거는 Main NormalButton에서 복사, w1.button)");
                return saved;
            }
            finally {
                Object.DestroyImmediate(root);
            }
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

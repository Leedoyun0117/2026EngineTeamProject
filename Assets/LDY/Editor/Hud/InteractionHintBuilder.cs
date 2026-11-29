using LDY.Hud.Core;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LDY.Hud.HudEditor {
    // InteractionHint.prefab 만들기와 열린 씬에 놓기. 프리팹이 이미 있으면 건드리지 않는다(사람이 고친 값 보존).
    internal static class InteractionHintBuilder {
        public const string PrefabPath = HudPaths.PrefabFolder + "/InteractionHint.prefab";
        private const int SortingOrder = 600;
        private const float PixelsPerUnit = 40f;
        private static readonly AbilityId[] Order = { AbilityId.Pause, AbilityId.Cut, AbilityId.Drag, AbilityId.Alpha, AbilityId.Zoom };

        public static void BuildPrefab(HudLog log) {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null) {
                log.Info("이미 있음, 건너뜀 " + PrefabPath);
                return;
            }

            var skin = AssetDatabase.LoadAssetAtPath<HudSkin>(HudPaths.Skin);
            var keys = AssetDatabase.LoadAssetAtPath<HudKeyMap>(HudPaths.KeyMap);
            var sprites = HudSprites.Load(log);
            if (skin == null || keys == null || sprites == null) {
                log.Warn("HudSkin/HudKeyMap/manifest 없음. HUD 메뉴 1~2번을 먼저 실행");
                return;
            }

            HudPaths.EnsureFolder(HudPaths.PrefabFolder);
            var root = new GameObject("InteractionHint");
            try {
                Build(new HudKit(skin, keys, sprites, log), root);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                log.Info("새 프리팹 " + PrefabPath);
            }
            finally {
                Object.DestroyImmediate(root);
            }
        }

        public static void AddToOpenScene(HudLog log) {
            BuildPrefab(log);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
                return;

            var scene = SceneManager.GetActiveScene();
            foreach (var root in scene.GetRootGameObjects()) {
                if (root.GetComponentInChildren<InteractionHintPresenter>(true) == null)
                    continue;

                log.Info($"{scene.name}에 이미 InteractionHint 있음({root.name}), 건너뜀");
                return;
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            Undo.RegisterCreatedObjectUndo(instance, "Add Interaction Hint");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            log.Info($"{scene.path}에 InteractionHint 추가");
        }

        private static void Build(HudKit kit, GameObject root) {
            var presenter = root.AddComponent<InteractionHintPresenter>();

            var viewObject = new GameObject("View", typeof(RectTransform)) { layer = 5 };
            viewObject.transform.SetParent(root.transform, false);
            var viewRect = (RectTransform)viewObject.transform;
            viewRect.sizeDelta = Vector2.zero;
            viewRect.localScale = Vector3.one / PixelsPerUnit;

            var canvas = viewObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.overrideSorting = true;
            canvas.sortingOrder = SortingOrder;
            var view = viewObject.AddComponent<InteractionHintView>();

            kit.Ui(viewRect, "Bubble", out var bubble);
            HudKit.Place(bubble, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(20f, 20f));
            kit.Image(bubble, "hud_tooltip");

            var slots = new Image[Order.Length];
            for (var i = 0; i < Order.Length; i++)
                slots[i] = Icon(kit, bubble, Order[i]);

            kit.Ui(bubble, "AbsorbText", out var textRect);
            var text = kit.Text(textRect, "[E] 흡수", HudKeyHint.Ink, TextAlignmentOptions.Center);
            text.gameObject.SetActive(false);

            Assign(view, bubble, slots, text, kit.Keys);
            HudKit.Wire(presenter, "view", view);
            viewObject.SetActive(false);
        }

        private static Image Icon(HudKit kit, RectTransform parent, AbilityId id) {
            kit.Ui(parent, "Icon_" + id, out var rect);
            HudKit.Place(rect, new Vector2(0.5f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(12f, 12f));
            var entry = kit.Skin.Find(id);
            var sprite = entry != null && entry.icon != null ? entry.icon : kit.Skin.emptyIcon;
            if (entry == null || entry.icon == null)
                kit.Log.Warn($"{id} 아이콘이 HudSkin에 없어 빈 아이콘으로 둠");

            var image = kit.Image(rect, sprite);
            rect.gameObject.SetActive(false);
            return image;
        }

        private static void Assign(InteractionHintView view, RectTransform bubble, Image[] images, TMP_Text text, HudKeyMap keys) {
            var so = new SerializedObject(view);
            so.FindProperty("bubble").objectReferenceValue = bubble;
            so.FindProperty("absorbText").objectReferenceValue = text;
            so.FindProperty("keyMap").objectReferenceValue = keys;
            var array = so.FindProperty("slots");
            array.arraySize = images.Length;
            for (var i = 0; i < images.Length; i++) {
                var element = array.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("id").enumValueIndex = (int)Order[i];
                element.FindPropertyRelative("image").objectReferenceValue = images[i];
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}

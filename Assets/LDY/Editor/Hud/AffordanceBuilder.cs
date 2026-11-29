using LDY.Hud.Core;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace LDY.Hud.HudEditor {
    // AffordanceView.prefab 한 개. 이미 있으면 건드리지 않는다. 그림은 프로젝트에 있는 HUD 그림만 쓴다.
    internal static class AffordanceBuilder {
        public const string PrefabPath = HudPaths.PrefabFolder + "/AffordanceView.prefab";
        private const int SortingOrder = 590;
        private const float PixelsPerUnit = 40f;
        private static readonly AbilityId[] BadgeOrder = { AbilityId.Cut, AbilityId.Zoom, AbilityId.Drag, AbilityId.Pause, AbilityId.Alpha };

        public static GameObject EnsurePrefab(HudLog log) {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (existing != null)
                return existing;

            var skin = AssetDatabase.LoadAssetAtPath<HudSkin>(HudPaths.Skin);
            var keys = AssetDatabase.LoadAssetAtPath<HudKeyMap>(HudPaths.KeyMap);
            var sprites = HudSprites.Load(log);
            if (skin == null || keys == null || sprites == null) {
                log.Warn("HudSkin/HudKeyMap/manifest 없음. LDY/HUD 1~2번을 먼저 실행");
                return null;
            }

            HudPaths.EnsureFolder(HudPaths.PrefabFolder);
            var root = new GameObject("AffordanceView", typeof(RectTransform)) { layer = 5 };
            try {
                Build(new HudKit(skin, keys, sprites, log), root);
                var saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                log.Info("새 프리팹 " + PrefabPath);
                return saved;
            }
            finally {
                Object.DestroyImmediate(root);
            }
        }

        private static void Build(HudKit kit, GameObject root) {
            var rect = (RectTransform)root.transform;
            rect.sizeDelta = Vector2.zero;
            rect.localScale = Vector3.one / PixelsPerUnit;
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.overrideSorting = true;
            canvas.sortingOrder = SortingOrder;
            canvas.enabled = false;
            var view = root.AddComponent<AffordanceView>();
            var driver = root.AddComponent<AffordanceDriver>();
            HudKit.Wire(driver, "view", view);

            var outline = Outline(kit, rect);
            var badgeRoot = BadgeRoot(kit, rect, out var icons);
            var keyCap = KeyCap(kit, rect, out var glyph);

            var so = new SerializedObject(view);
            so.FindProperty("outline").objectReferenceValue = outline;
            so.FindProperty("badgeRoot").objectReferenceValue = badgeRoot;
            so.FindProperty("keyCap").objectReferenceValue = keyCap;
            so.FindProperty("keyGlyph").objectReferenceValue = glyph;
            so.FindProperty("keyMap").objectReferenceValue = kit.Keys;
            var array = so.FindProperty("badges");
            array.arraySize = icons.Length;
            for (var i = 0; i < icons.Length; i++) {
                var element = array.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("id").enumValueIndex = (int)BadgeOrder[i];
                element.FindPropertyRelative("icon").objectReferenceValue = icons[i];
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static RectTransform Outline(HudKit kit, RectTransform parent) {
            kit.Ui(parent, "SelectOutline", out var rect);
            HudKit.Place(rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(16f, 16f));
            var frames = kit.Sprites.Frames("hud_select_ylw");
            var image = kit.Image(rect, frames.Length > 0 ? frames[0] : null, Image.Type.Sliced);
            image.fillCenter = false;
            var animator = rect.gameObject.AddComponent<ImageFrameAnimator>();
            HudKit.Frames(animator, frames, kit.Sprites.FrameMilliseconds("hud_select_ylw"));
            HudKit.Wire(animator, "image", image);
            rect.gameObject.SetActive(false);
            return rect;
        }

        private static RectTransform BadgeRoot(HudKit kit, RectTransform parent, out Image[] icons) {
            kit.Ui(parent, "Badge", out var badge);
            HudKit.Place(badge, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(20f, 20f));
            kit.Image(badge, "hud_tooltip");

            icons = new Image[BadgeOrder.Length];
            for (var i = 0; i < BadgeOrder.Length; i++) {
                kit.Ui(badge, "Icon_" + BadgeOrder[i], out var icon);
                HudKit.Place(icon, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(16f, 16f));
                var entry = kit.Skin.Find(BadgeOrder[i]);
                var sprite = entry != null && entry.icon != null ? entry.icon : kit.Skin.emptyIcon;
                if (entry == null || entry.icon == null)
                    kit.Log.Warn($"{BadgeOrder[i]} 아이콘이 HudSkin에 없어 빈 아이콘으로 둠(아트 없음)");
                icons[i] = kit.Image(icon, sprite);
                icon.gameObject.SetActive(false);
            }

            badge.gameObject.SetActive(false);
            return badge;
        }

        private static RectTransform KeyCap(HudKit kit, RectTransform parent, out TMP_Text glyph) {
            kit.Ui(parent, "AbsorbKey", out var cap);
            HudKit.Place(cap, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(14f, 14f));
            kit.Image(cap, "hud_keycap");
            kit.Ui(cap, "Glyph", out var text);
            HudKit.Stretch(text, 0f, 0f, 0f, 0f);
            glyph = kit.Text(text, kit.Keys.Glyph(HudKey.Absorb), HudKeyHint.Ink, TextAlignmentOptions.Center);
            cap.gameObject.SetActive(false);
            return cap;
        }
    }
}

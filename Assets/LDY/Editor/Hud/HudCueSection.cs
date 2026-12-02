using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LDY.Hud.HudEditor {
    // WorldLayer/AbilityCues: 능력으로 쓸 수 있는 대상 위 말풍선(템플릿 + 풀) + AbilityCuePresenter. 외곽선은 실행 중에 대상에 붙는다.
    internal static class HudCueSection {
        private const int BubbleSize = 16;

        public static void Build(HudKit kit, RectTransform canvas) {
            var layer = canvas.Find("WorldLayer") as RectTransform;
            if (layer == null) {
                kit.Log.Warn("WorldLayer 없음. 능력 표시 말풍선을 만들지 않음");
                return;
            }

            if (kit.Ui(layer, "AbilityCues", out var container))
                HudKit.Stretch(container, 0f, 0f, 0f, 0f);

            var template = Bubble(kit, container);
            var pool = HudKit.Component<CueBubblePool>(container.gameObject);
            HudKit.Wire(pool, "template", template);

            var presenter = HudKit.Component<AbilityCuePresenter>(container.gameObject);
            HudKit.Wire(presenter, "skin", kit.Skin);
            HudKit.Wire(presenter, "keyMap", kit.Keys);
            HudKit.Wire(presenter, "bubbles", pool);
        }

        private static CueBubbleView Bubble(HudKit kit, RectTransform container) {
            if (kit.Ui(container, "Bubble", out var root)) {
                HudKit.Place(root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), Vector2.zero, Vector2.zero);
                root.gameObject.AddComponent<CanvasGroup>();
                root.gameObject.SetActive(false);
            }

            if (kit.Ui(root, "Body", out var body)) {
                HudKit.Place(body, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(BubbleSize, BubbleSize));
                kit.Image(body, "hud_tooltip");
            }

            if (kit.Ui(body, "Icon", out var icon)) {
                HudKit.Place(icon, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(BubbleSize, BubbleSize));
                kit.Image(icon, kit.Skin.emptyIcon);
            }

            if (kit.Ui(root, "KeyCap", out var cap)) {
                HudKit.Place(cap, new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(BubbleSize * 0.5f + 2f, 2f), new Vector2(12f, 12f));
                kit.Image(cap, "hud_keycap");
                cap.gameObject.SetActive(false);
            }

            if (kit.Ui(cap, "Glyph", out var glyph)) {
                HudKit.Stretch(glyph, 0f, 0f, 0f, 0f);
                kit.Text(glyph, kit.Keys.Glyph(HudKey.UseSkill), HudKeyHint.Ink, TextAlignmentOptions.Center);
            }

            var view = HudKit.Component<CueBubbleView>(root.gameObject);
            HudKit.Wire(view, "icon", icon.GetComponent<Image>());
            HudKit.Wire(view, "keyCap", cap.gameObject);
            HudKit.Wire(view, "keyGlyph", glyph.GetComponent<TMP_Text>());
            HudKit.Wire(view, "group", root.GetComponent<CanvasGroup>());
            return view;
        }
    }
}

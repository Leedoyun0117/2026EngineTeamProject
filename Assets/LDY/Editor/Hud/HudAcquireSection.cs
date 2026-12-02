using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LDY.Hud.HudEditor {
    // 능력 획득 연출: Canvas/Acquire(날아가는 아이콘, 위쪽 배너, 효과음) + 작업표시줄 능력 칸의 흰 테두리.
    internal static class HudAcquireSection {
        private const float BannerTop = -24f;

        public static void Build(HudKit kit, RectTransform canvas) {
            var slot = canvas.Find("Taskbar/AbilitySlot") as RectTransform;
            if (slot == null) {
                kit.Log.Warn("Taskbar/AbilitySlot 없음. 획득 연출을 만들지 않음");
                return;
            }

            if (kit.Ui(canvas, "Acquire", out var root)) {
                HudKit.Stretch(root, 0f, 0f, 0f, 0f);
                root.SetAsLastSibling();
            }

            var flight = Flight(kit, root);
            var banner = Banner(kit, root);
            var flash = SlotFlash(kit, slot);

            var source = HudKit.Component<AudioSource>(root.gameObject, out var addedSource);
            if (addedSource)
                source.playOnAwake = false;
            var sfx = HudKit.Component<AcquireSfx>(root.gameObject);

            var presenter = HudKit.Component<AbilityAcquirePresenter>(root.gameObject);
            HudKit.Wire(presenter, "skin", kit.Skin);
            HudKit.Wire(presenter, "keyMap", kit.Keys);
            HudKit.Wire(presenter, "flight", flight);
            HudKit.Wire(presenter, "slotFlash", flash);
            HudKit.Wire(presenter, "banner", banner);
            HudKit.Wire(presenter, "sfx", sfx);
        }

        private static AcquireFlightView Flight(HudKit kit, RectTransform root) {
            if (kit.Ui(root, "Flight", out var rect)) {
                HudKit.Place(rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(16f, 16f));
                kit.Image(rect, kit.Skin.emptyIcon);
                rect.gameObject.SetActive(false);
            }

            var view = HudKit.Component<AcquireFlightView>(rect.gameObject);
            HudKit.Wire(view, "icon", rect.GetComponent<Image>());
            return view;
        }

        private static AcquireBannerView Banner(HudKit kit, RectTransform root) {
            if (kit.Ui(root, "Banner", out var banner)) {
                HudKit.Place(banner, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, BannerTop), new Vector2(0f, 20f));
                banner.gameObject.AddComponent<IntegerScaleFit>();
            }

            if (kit.Ui(banner, "Body", out var body)) {
                HudKit.Place(body, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 20f));
                kit.Image(body, "hud_tooltip");
                HudKit.Row(body, new RectOffset(3, 5, 2, 2), 4f, TextAnchor.MiddleLeft);
                HudKit.FitWidth(body);
                body.gameObject.SetActive(false);
            }

            if (kit.Ui(body, "Icon", out var icon)) {
                icon.sizeDelta = new Vector2(16f, 16f);
                kit.Image(icon, kit.Skin.emptyIcon);
            }

            if (kit.Ui(body, "Title", out var title)) {
                title.sizeDelta = new Vector2(0f, 12f);
                kit.Text(title, "", HudKeyHint.Ink, TextAlignmentOptions.Left);
            }

            if (kit.Ui(body, "Hint", out var hint)) {
                hint.sizeDelta = new Vector2(0f, 12f);
                kit.Text(hint, "", HudKeyHint.DisabledInk, TextAlignmentOptions.Left);
            }

            var view = HudKit.Component<AcquireBannerView>(banner.gameObject);
            HudKit.Wire(view, "body", body.gameObject);
            HudKit.Wire(view, "icon", icon.GetComponent<Image>());
            HudKit.Wire(view, "title", title.GetComponent<TMP_Text>());
            HudKit.Wire(view, "hint", hint.GetComponent<TMP_Text>());
            return view;
        }

        private static SlotFlashView SlotFlash(HudKit kit, RectTransform slot) {
            if (kit.Ui(slot, "FlashBorder", out var border)) {
                HudKit.Stretch(border, 0f, 0f, 0f, 0f);
                Line(kit, border, "Top", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f));
                Line(kit, border, "Bottom", Vector2.zero, new Vector2(1f, 0f), new Vector2(0f, 1f));
                Line(kit, border, "Left", Vector2.zero, new Vector2(0f, 1f), new Vector2(1f, 0f));
                Line(kit, border, "Right", new Vector2(1f, 0f), Vector2.one, new Vector2(1f, 0f));
                border.gameObject.SetActive(false);
            }

            var view = HudKit.Component<SlotFlashView>(slot.gameObject);
            HudKit.Wire(view, "border", border.gameObject);
            HudKit.Wire(view, "icon", slot.Find("Icon"));
            return view;
        }

        private static void Line(HudKit kit, RectTransform parent, string name, Vector2 min, Vector2 max, Vector2 size) {
            if (!kit.Ui(parent, name, out var line))
                return;

            line.anchorMin = min;
            line.anchorMax = max;
            line.pivot = new Vector2(min.x == max.x ? min.x : 0.5f, min.y == max.y ? min.y : 0.5f);
            line.anchoredPosition = Vector2.zero;
            line.sizeDelta = size;
            kit.Image(line, (Sprite)null).color = Color.white;
        }
    }
}

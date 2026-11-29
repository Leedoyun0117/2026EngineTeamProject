using System;
using LDY.Hud.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LDY.Hud {
    [Serializable]
    public sealed class HintIconSlot {
        public AbilityId id;
        public Image image;
    }

    // 대상 위에 뜨는 월드 스페이스 말풍선. 캔버스 1픽셀 = 월드 1/pixelsPerUnit이라 크기·위치를 픽셀에 맞춘다.
    public sealed class InteractionHintView : MonoBehaviour {
        [SerializeField] private RectTransform bubble;
        [SerializeField] private HintIconSlot[] slots = Array.Empty<HintIconSlot>();
        [SerializeField] private TMP_Text absorbText;
        [SerializeField] private HudKeyMap keyMap;
        [SerializeField] private string absorbFormat = "[{0}] 흡수";
        [SerializeField] [Min(1f)] private float pixelsPerUnit = 40f;
        [SerializeField] [Min(1)] private int iconSize = 12;
        [SerializeField] [Min(0)] private int iconGap = 2;
        [SerializeField] [Min(0)] private int padding = 3;
        [SerializeField] [Min(1)] private int absorbLineHeight = 12;
        [SerializeField] [Min(0f)] private float gapAboveTarget = 0.15f;
        [SerializeField] [Range(0f, 1f)] private float dimAlpha = 0.35f;

        public void Show(HintDisplay display, HudRect target) {
            if (display.IsEmpty) {
                Hide();
                return;
            }

            if (!gameObject.activeSelf)
                gameObject.SetActive(true);

            var iconCount = ApplyIcons(display);
            var absorbWidth = ApplyAbsorb(display.ShowAbsorb);
            var iconsWidth = iconCount == 0 ? 0 : iconCount * iconSize + (iconCount - 1) * iconGap;
            var rows = (iconCount > 0 ? 1 : 0) + (display.ShowAbsorb ? 1 : 0);
            var width = Mathf.Max(iconsWidth, Mathf.CeilToInt(absorbWidth)) + padding * 2;
            var height = (iconCount > 0 ? iconSize : 0) + (display.ShowAbsorb ? absorbLineHeight : 0) +
                         (rows > 1 ? iconGap : 0) + padding * 2;

            Layout(iconCount, iconsWidth, display.ShowAbsorb, width, height);
            var pixel = 1f / pixelsPerUnit;
            transform.position = new Vector3(PixelSnap.Snap(target.CenterX, pixel),
                PixelSnap.Snap(target.Top + gapAboveTarget, pixel), transform.position.z);
        }

        public void Hide() {
            if (gameObject.activeSelf)
                gameObject.SetActive(false);
        }

        private int ApplyIcons(HintDisplay display) {
            var shown = 0;
            foreach (var slot in slots) {
                if (slot?.image == null)
                    continue;

                var found = false;
                var lit = false;
                if (display.Icons != null) {
                    foreach (var icon in display.Icons) {
                        if (icon.Id != slot.id)
                            continue;
                        found = true;
                        lit = icon.Lit;
                        break;
                    }
                }

                slot.image.gameObject.SetActive(found);
                if (!found)
                    continue;

                var color = slot.image.color;
                color.a = lit ? 1f : dimAlpha;
                slot.image.color = color;
                shown++;
            }

            return shown;
        }

        private float ApplyAbsorb(bool visible) {
            if (absorbText == null)
                return 0f;

            absorbText.gameObject.SetActive(visible);
            if (!visible)
                return 0f;

            var glyph = keyMap != null ? keyMap.Glyph(HudKey.Absorb) : "E";
            absorbText.text = string.Format(absorbFormat, glyph);
            return absorbText.GetPreferredValues(absorbText.text).x;
        }

        // 말풍선은 아래 가운데가 기준점. 윗줄에 아이콘, 아랫줄에 흡수 문구.
        private void Layout(int iconCount, int iconsWidth, bool absorb, int width, int height) {
            if (bubble != null)
                bubble.sizeDelta = new Vector2(width, height);

            var top = height - padding;
            if (iconCount > 0) {
                var x = -iconsWidth * 0.5f;
                foreach (var slot in slots) {
                    if (slot?.image == null || !slot.image.gameObject.activeSelf)
                        continue;

                    var rect = (RectTransform)slot.image.transform;
                    rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
                    rect.pivot = new Vector2(0f, 1f);
                    rect.sizeDelta = new Vector2(iconSize, iconSize);
                    rect.anchoredPosition = new Vector2(PixelSnap.Snap(x), top);
                    x += iconSize + iconGap;
                }

                top -= iconSize + iconGap;
            }

            if (absorb && absorbText != null) {
                var rect = absorbText.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
                rect.pivot = new Vector2(0.5f, 1f);
                rect.sizeDelta = new Vector2(width - padding * 2, absorbLineHeight);
                rect.anchoredPosition = new Vector2(0f, top);
            }
        }
    }
}

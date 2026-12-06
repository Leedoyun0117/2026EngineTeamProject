using LDY.Ending.Core;
using LDY.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace LDY.Ending {
    // 가운데 캐릭터. 복원 중에는 흐린 실루엣, 나타날 때 원래 색으로 밝아지며 주위에 십자 반짝임이 차례로 터진다.
    internal sealed class CharacterView {
        private static readonly Color SilhouetteColor = new Color(0.12f, 0.12f, 0.16f, 1f);

        // 반짝임 자리(캐릭터 크기 대비)와 터지는 순서 간격(나타남 진행 비율)
        private static readonly Vector2[] SparkleSpots = {
            new Vector2(-0.55f, 0.45f), new Vector2(0.55f, 0.3f), new Vector2(-0.4f, -0.45f), new Vector2(0.5f, -0.5f),
            new Vector2(0f, 0.65f)
        };

        private const float SparkleGap = 0.12f;
        private const float SparkleLife = 0.4f;
        private const float SparkleLength = 12f;
        private const float SparkleThickness = 2f;

        private readonly Image _image;
        private readonly RectTransform[] _sparkles;

        public CharacterView(UiFactory ui, Transform parent, Sprite sprite, float size, Vector2 center) {
            _image = ui.NewImage("Character", parent, sprite, Color.white);
            _image.type = Image.Type.Simple;
            _image.preserveAspect = true;
            var fit = EndingUi.Fit(sprite, size);
            EndingUi.Center(_image.rectTransform, center.x, center.y, fit.x, fit.y);
            _image.enabled = false;

            _sparkles = new RectTransform[SparkleSpots.Length];
            for (var i = 0; i < SparkleSpots.Length; i++) {
                var root = UiFactory.Rect("Sparkle" + i, parent);
                EndingUi.Center(root, center.x + SparkleSpots[i].x * fit.x, center.y + SparkleSpots[i].y * fit.y,
                    SparkleLength, SparkleLength);
                EndingUi.Center(ui.Solid("H", root, Color.white).rectTransform, 0f, 0f, SparkleLength, SparkleThickness);
                EndingUi.Center(ui.Solid("V", root, Color.white).rectTransform, 0f, 0f, SparkleThickness, SparkleLength);
                root.gameObject.SetActive(false);
                _sparkles[i] = root;
            }
        }

        public void Apply(EndingFrame f) {
            var alpha = EndingLook.CharacterAlpha(f);
            EndingUi.SetVisible(_image, alpha > 0f);
            if (alpha > 0f) {
                var c = Color.Lerp(SilhouetteColor, Color.white, EndingLook.CharacterLight(f));
                c.a = alpha;
                _image.color = c;
            }

            var sparkle = EndingLook.Sparkle(f);
            for (var i = 0; i < _sparkles.Length; i++) {
                var t = sparkle < 0f ? -1f : (sparkle - i * SparkleGap) / SparkleLife;
                var visible = t > 0f && t < 1f;
                EndingUi.SetActive(_sparkles[i].gameObject, visible);
                if (!visible) continue;
                // 0 → 1 → 0 으로 커졌다 작아진다. 픽셀이 뭉개지지 않게 0.25 단위로 끊는다.
                var s = Mathf.Round(Mathf.Sin(t * Mathf.PI) * 4f) / 4f;
                _sparkles[i].localScale = new Vector3(s, s, 1f);
            }
        }
    }
}

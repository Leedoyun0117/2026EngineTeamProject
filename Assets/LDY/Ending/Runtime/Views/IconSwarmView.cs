using LDY.Ending.Core;
using LDY.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace LDY.Ending {
    // 모은 파일 아이콘들이 화면 가장자리에서 캐릭터 자리로 모여 흡수된다. 개수 = 클리어한 스테이지 수(최대값까지).
    internal sealed class IconSwarmView {
        // 출발점이 놓이는 사각형(가운데 기준 반폭·반높이). 640x360 캔버스 가장자리 바로 안쪽.
        private const float EdgeHalfWidth = 296f;
        private const float EdgeHalfHeight = 160f;

        // 복원 구간 시작에 아이콘이 나타나는 시간(초)
        private const float AppearSeconds = 0.3f;

        private readonly Image[] _icons;
        private readonly Vector2[] _starts;
        private readonly Vector2 _target;
        private readonly float _stagger;

        public IconSwarmView(UiFactory ui, Transform parent, Sprite sprite, int count, float size, Vector2 target,
            float stagger) {
            _target = target;
            _stagger = stagger;
            _icons = new Image[count];
            _starts = new Vector2[count];
            var fit = EndingUi.Fit(sprite, size);
            for (var i = 0; i < count; i++) {
                var image = ui.NewImage("Icon" + i, parent, sprite, Color.white);
                image.type = Image.Type.Simple;
                image.preserveAspect = true;
                EndingUi.Center(image.rectTransform, 0f, 0f, fit.x, fit.y);
                EndingLook.EdgePoint(i, count, EdgeHalfWidth, EdgeHalfHeight, out var x, out var y);
                _starts[i] = new Vector2(x, y);
                image.enabled = false;
                _icons[i] = image;
            }
        }

        public void Apply(EndingFrame f) {
            var restoring = f.Phase == EndingPhase.Restore;
            var appear = restoring ? (AppearSeconds <= 0f ? 1f : Mathf.Clamp01(f.Local / AppearSeconds)) : 0f;
            for (var i = 0; i < _icons.Length; i++) {
                var icon = _icons[i];
                var travel = EndingLook.IconTravel(f, i, _icons.Length, _stagger);
                var visible = restoring && travel < 1f;
                EndingUi.SetVisible(icon, visible);
                if (!visible) continue;
                var p = Vector2.Lerp(_starts[i], _target, travel);
                icon.rectTransform.anchoredPosition = new Vector2(Mathf.Round(p.x), Mathf.Round(p.y));
                var scale = 1f - 0.5f * travel;
                icon.rectTransform.localScale = new Vector3(scale, scale, 1f);
                EndingUi.SetAlpha(icon, appear);
            }
        }
    }
}

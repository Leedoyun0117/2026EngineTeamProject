using LDY.Ending.Core;
using LDY.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace LDY.Ending {
    // 엔딩 오버레이 한 장. 런타임에 만들고(씬 수정 없음) 구간 값(EndingFrame)을 받아 각 부분 뷰에 나눠 준다.
    // 그리는 순서: 검은 바탕 → 캐릭터 → 아이콘 → 복원 창 → 글 → 포인터 → 건너뛰기 안내 → 마지막 암전.
    internal sealed class EndingCanvas {
        private static readonly Vector2 WindowCenter = new Vector2(0f, 72f);
        private static readonly Vector2 CharacterCenter = new Vector2(0f, -16f);
        private static readonly Vector2 CaptionCenter = new Vector2(0f, -104f);

        private readonly Image _backdrop;
        private readonly Image _curtain;
        private readonly CharacterView _character;
        private readonly IconSwarmView _icons;
        private readonly RestoreWindowView _window;
        private readonly CaptionView _caption;
        private readonly SoftCursorView _pointer;
        private readonly SkipHintView _skip;
        private readonly EndingSettings _settings;
        private readonly string[] _lines;
        private bool _black;

        public EndingCanvas(Transform owner, EndingSettings settings, EndingScript script, UiSkin skin, Sprite icon,
            Sprite character, int iconCount) {
            _settings = settings;
            _lines = new[] {
                script != null ? script.line1 : null,
                script != null ? script.line2 : null,
                script != null ? script.line3 : null
            };

            var ui = new UiFactory(skin);
            var canvas = UiFactory.CreateCanvas("EndingCanvas", settings.sortingOrder, owner);
            var root = (RectTransform)canvas.transform;

            _backdrop = ui.Solid("Backdrop", root, new Color(0f, 0f, 0f, 0f));
            _backdrop.raycastTarget = true; // 엔딩 동안 뒤의 UI(HUD 버튼, 선택 화면 아이콘)가 눌리지 않게
            UiFactory.Stretch(_backdrop.rectTransform);

            _character = new CharacterView(ui, root, character, settings.characterSize, CharacterCenter);
            _icons = new IconSwarmView(ui, root, icon, iconCount, settings.iconSize, CharacterCenter, settings.iconStagger);
            _window = new RestoreWindowView(ui, root, script, WindowCenter);
            _caption = new CaptionView(ui, root, settings, CaptionCenter);
            _pointer = new SoftCursorView(ui, root, character, settings.pointerSize);
            _skip = new SkipHintView(ui, root, script != null ? script.skipHint : null);

            _curtain = ui.Solid("Curtain", root, new Color(0f, 0f, 0f, 0f));
            UiFactory.Stretch(_curtain.rectTransform);
            _curtain.enabled = false;
        }

        public void Apply(EndingFrame f, float skipProgress, bool canSkip) {
            if (_black) return;
            EndingUi.SetAlpha(_backdrop, EndingLook.BackdropAlpha(f));
            _character.Apply(f);
            _icons.Apply(f);
            _window.Apply(EndingLook.WindowOpen(f), EndingLook.BarProgress(f), EndingLook.Percent(f));
            ApplyLines(f);
            _pointer.Apply(EndingLook.PointerAlpha(f));
            _skip.Apply(canSkip && f.Phase >= EndingPhase.Blackout, skipProgress);
            SetCurtain(EndingLook.CurtainAlpha(f));
        }

        // 끝난 뒤 복귀 씬이 열릴 때까지 화면을 검게 덮어 둔다. 이후 Apply는 무시한다.
        public void ShowBlack() {
            _black = true;
            EndingUi.SetAlpha(_backdrop, 1f);
            _skip.Apply(false, 0f);
            _pointer.Apply(0f);
            SetCurtain(1f);
        }

        private void ApplyLines(EndingFrame f) {
            var cps = _settings.charsPerSecond;
            var fade = _settings.lineFadeSeconds;
            if (TryLine(f, EndingPhase.Line1, _lines[0], cps, fade, true)) return;
            if (TryLine(f, EndingPhase.Line2, _lines[1], cps, fade, true)) return;
            if (TryLine(f, EndingPhase.Pointer, _lines[2], cps, fade, false)) return;
            _caption.Show(null, 0, 0f);
        }

        private bool TryLine(EndingFrame f, EndingPhase phase, string text, float cps, float fade, bool fadeAtEnd) {
            EndingLook.Line(f, phase, text?.Length ?? 0, cps, fade, fadeAtEnd, out var visible, out var alpha);
            if (alpha <= 0f) return false;
            _caption.Show(text, visible, alpha);
            return true;
        }

        private void SetCurtain(float alpha) {
            EndingUi.SetVisible(_curtain, alpha > 0f);
            if (alpha > 0f) EndingUi.SetAlpha(_curtain, alpha);
        }
    }
}

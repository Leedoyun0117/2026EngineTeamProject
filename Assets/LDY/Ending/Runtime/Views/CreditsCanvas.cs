using System.Collections.Generic;
using LDY.Ending.Core;
using LDY.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace LDY.Ending {
    // 크레딧 오버레이 한 장. 런타임에 만들고(씬 수정 없음) 구간 값(CreditsFrame)을 받아 부분 뷰에 나눠 준다.
    // 그리는 순서: 검은 바탕 → 크레딧 창 → 건너뛰기 안내 → 마지막 암전.
    internal sealed class CreditsCanvas {
        private readonly Image _backdrop;
        private readonly Image _curtain;
        private readonly CreditsWindowView _window;
        private readonly SkipHintView _skip;
        private bool _black;

        public CreditsCanvas(Transform owner, EndingSettings settings, UiSkin skin, IReadOnlyList<CreditLine> lines) {
            var ui = new UiFactory(skin);
            var canvas = UiFactory.CreateCanvas("CreditsCanvas", settings.sortingOrder, owner);
            var root = (RectTransform)canvas.transform;

            _backdrop = ui.Solid("Backdrop", root, new Color(0f, 0f, 0f, 0f));
            _backdrop.raycastTarget = true; // 크레딧 동안 뒤의 UI(HUD 버튼, 선택 화면 아이콘)가 눌리지 않게
            UiFactory.Stretch(_backdrop.rectTransform);

            _window = new CreditsWindowView(ui, root, settings, lines);
            _skip = new SkipHintView(ui, root, settings.script != null ? settings.script.skipHint : null);

            _curtain = ui.Solid("Curtain", root, new Color(0f, 0f, 0f, 0f));
            UiFactory.Stretch(_curtain.rectTransform);
            _curtain.enabled = false;
        }

        public CreditsLayout Layout => _window.Layout;

        public void Apply(CreditsFrame f, float skipProgress, bool canSkip) {
            if (_black) return;
            CreditsUi.SetAlpha(_backdrop, CreditsLook.BackdropAlpha(f));
            _window.Apply(CreditsLook.WindowVisible(f), CreditsLook.ScrollOffset(f, Layout.ScrollDistance));
            _skip.Apply(canSkip && f.Phase >= CreditsPhase.Blackout, skipProgress);
            SetCurtain(CreditsLook.CurtainAlpha(f));
        }

        // 끝난 뒤 복귀 씬이 열릴 때까지 화면을 검게 덮어 둔다. 이후 Apply는 무시한다.
        public void ShowBlack() {
            _black = true;
            CreditsUi.SetAlpha(_backdrop, 1f);
            _skip.Apply(false, 0f);
            SetCurtain(1f);
        }

        private void SetCurtain(float alpha) {
            CreditsUi.SetVisible(_curtain, alpha > 0f);
            if (alpha > 0f) CreditsUi.SetAlpha(_curtain, alpha);
        }
    }
}

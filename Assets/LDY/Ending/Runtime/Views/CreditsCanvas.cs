using System.Collections.Generic;
using LDY.Ending.Core;
using LDY.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace LDY.Ending {
    // 런타임 생성 오버레이(씬 수정 없음). CreditsFrame을 받아 부분 뷰에 분배
    // 그리기 순서: 검은 바탕 → 크레딧 창 → 스킵 안내 → 마지막 암전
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
            _backdrop.raycastTarget = true; // 크레딧 중 뒤쪽 UI(HUD 버튼, 선택 화면 아이콘) 클릭 차단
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

        // 복귀 씬 열릴 때까지 검게 덮어 둠. 이후 Apply는 무시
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

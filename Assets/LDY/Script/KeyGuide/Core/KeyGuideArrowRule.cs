namespace LDY.KeyGuide.Core {
    public enum KeyGuideArrowState {
        Normal,
        Pressed,
        Disabled
    }

    // 화살표 한 개의 모양을 정한다. 비활성이 가장 우선이다(눌러도 눌림으로 안 보인다).
    public static class KeyGuideArrowRule {
        public static KeyGuideArrowState StateOf(bool enabled, bool pressed) {
            if (!enabled) return KeyGuideArrowState.Disabled;
            return pressed ? KeyGuideArrowState.Pressed : KeyGuideArrowState.Normal;
        }

        // ◀ 은 첫 장에서, ▶ 은 마지막 장에서 비활성
        public static bool PreviousEnabled(KeyGuidePager pager) => pager.CanGoPrevious;
        public static bool NextEnabled(KeyGuidePager pager) => pager.CanGoNext;

        // ▶ 깜빡임은 "다음 장이 있는데 아직 끝까지 안 봤을 때"만
        public static bool NextBlinks(KeyGuidePager pager) => pager.CanGoNext && !pager.ReachedEnd;

        // 닫기 버튼 강조는 마지막 장에서만
        public static bool CloseHighlighted(KeyGuidePager pager) => pager.IsLast && pager.CanClose;
    }
}

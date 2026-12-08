namespace LDY.Ending.Core {
    // 구간(CreditsFrame) → 화면 값. 뷰는 이 값만 받아서 그림. 엔진 타입 의존 없음
    public static class CreditsLook {
        // 대기 0 → 암전 구간에 차오름 → 이후 1
        public static float BackdropAlpha(CreditsFrame f) {
            if (f.Phase == CreditsPhase.Delay) return 0f;
            return f.Phase == CreditsPhase.Blackout ? f.Progress : 1f;
        }

        // 창 위를 덮는 마지막 암전
        public static float CurtainAlpha(CreditsFrame f) {
            if (f.Phase == CreditsPhase.FadeOut) return f.Progress;
            return f.Phase == CreditsPhase.Done ? 1f : 0f;
        }

        // 마지막 암전 동안엔 커튼이 덮음
        public static bool WindowVisible(CreditsFrame f) => f.Phase >= CreditsPhase.Scroll;

        // 스크롤 전 0, 스크롤 중 등속, 이후 끝 위치 고정
        public static float ScrollOffset(CreditsFrame f, float distance) {
            if (distance <= 0f || f.Phase < CreditsPhase.Scroll) return 0f;
            return f.Phase == CreditsPhase.Scroll ? f.Progress * distance : distance;
        }

        // 속도 0 이하면 0(즉시 끝 위치)
        public static float ScrollSeconds(float distance, float pixelsPerSecond) {
            if (distance <= 0f || pixelsPerSecond <= 0f) return 0f;
            return distance / pixelsPerSecond;
        }
    }
}

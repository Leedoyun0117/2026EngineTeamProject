namespace LDY.Ending.Core {
    // 구간(CreditsFrame) → 화면 값. 뷰는 이 값만 받아 그린다. 엔진 타입을 쓰지 않는다.
    public static class CreditsLook {
        // 화면을 덮는 검은 바탕. 기다림 0 → 암전 구간에 차오름 → 이후 1
        public static float BackdropAlpha(CreditsFrame f) {
            if (f.Phase == CreditsPhase.Delay) return 0f;
            return f.Phase == CreditsPhase.Blackout ? f.Progress : 1f;
        }

        // 창 위를 덮는 마지막 암전
        public static float CurtainAlpha(CreditsFrame f) {
            if (f.Phase == CreditsPhase.FadeOut) return f.Progress;
            return f.Phase == CreditsPhase.Done ? 1f : 0f;
        }

        // 크레딧 창은 암전이 끝난 뒤부터 보인다(마지막 암전 동안에는 커튼이 덮는다).
        public static bool WindowVisible(CreditsFrame f) => f.Phase >= CreditsPhase.Scroll;

        // 스크롤 위치(0 → distance). 스크롤 전 0, 스크롤 중 일정한 속도, 이후 끝 위치 고정.
        public static float ScrollOffset(CreditsFrame f, float distance) {
            if (distance <= 0f || f.Phase < CreditsPhase.Scroll) return 0f;
            return f.Phase == CreditsPhase.Scroll ? f.Progress * distance : distance;
        }

        // 거리(px)를 속도(px/초)로 흘리는 데 걸리는 시간. 속도가 0 이하면 0(바로 끝 위치).
        public static float ScrollSeconds(float distance, float pixelsPerSecond) {
            if (distance <= 0f || pixelsPerSecond <= 0f) return 0f;
            return distance / pixelsPerSecond;
        }
    }
}

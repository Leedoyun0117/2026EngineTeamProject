using System;

namespace LDY.Flow.Core {
    // 도착 노드 창의 한 순간. 엔진 의존 없음
    public readonly struct ArrivalNodeFrame {
        public ArrivalNodeFrame(bool nodeLit, bool liftDue) {
            NodeLit = nodeLit;
            LiftDue = liftDue;
        }

        // 깜빡임 중엔 꺼진 칸이 섞임
        public bool NodeLit { get; }

        // 머무름 종료 = 창이 올라가기 시작하는 시점(입력 잠금 해제 + 타이머 시작)
        public bool LiftDue { get; }
    }

    // 자동 이동으로 새 스테이지 도착 시 노드 창 시간 배분. 엔진 의존 없음
    // 창이 내려오는 동안(lead) 꺼짐 → 내려온 뒤 켜짐·꺼짐·켜짐 두 번 깜빡이고 켜진 채 머묾(도트식 칸 단위 깜빡임)
    // holdSeconds는 창이 뜬 시점부터 카운트. 올라가는 모션은 UiSlideIn(닫힘) 담당, 여기선 시작 시점만 알림
    public static class ArrivalNodeProgress {
        public const float BlinkStepSeconds = 0.1f;
        public const float LiftFlickerSeconds = 0.04f;

        public static ArrivalNodeFrame At(float elapsedSeconds, float holdSeconds, float leadSeconds) {
            var liftDue = holdSeconds <= 0f || elapsedSeconds >= holdSeconds;
            return new ArrivalNodeFrame(NodeLit(elapsedSeconds, leadSeconds), liftDue);
        }

        // lead 전: 꺼짐 / 0..1칸: 켜짐 / 1..2칸: 꺼짐 / 이후: 켜짐 유지
        public static bool NodeLit(float elapsedSeconds, float leadSeconds) {
            var since = elapsedSeconds - Math.Max(0f, leadSeconds);
            if (since < 0f) return false;
            var step = (int)Math.Floor(since / BlinkStepSeconds);
            return step != 1;
        }

        // 칸 단위로 번갈아 깜빡이며 사라짐(첫 칸은 보임)
        public static bool LiftVisible(float liftElapsedSeconds) {
            if (liftElapsedSeconds < 0f) return true;
            var step = (int)Math.Floor(liftElapsedSeconds / LiftFlickerSeconds);
            return step % 2 == 0;
        }

        // 스킵 허용 시점은 클리어 창과 같은 규칙
        public static bool CanSkip(float elapsedSeconds, float armSeconds) =>
            ClearNodeProgress.CanSkip(elapsedSeconds, armSeconds);
    }
}

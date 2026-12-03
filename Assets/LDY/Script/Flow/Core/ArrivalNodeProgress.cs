using System;

namespace LDY.Flow.Core {
    // 도착 노드 창의 한 순간. 엔진을 모른다.
    public readonly struct ArrivalNodeFrame {
        public ArrivalNodeFrame(bool nodeLit, bool liftDue) {
            NodeLit = nodeLit;
            LiftDue = liftDue;
        }

        // 새 노드가 켜져 있는가(깜빡임 중에는 꺼진 칸이 섞인다)
        public bool NodeLit { get; }

        // 머무름이 끝났다. 창이 위로 올라가기 시작할 때다(이때 입력 잠금을 풀고 타이머가 흐르기 시작한다).
        public bool LiftDue { get; }
    }

    // 자동 이동으로 새 스테이지에 도착했을 때의 노드 창 시간 배분. 엔진을 모른다.
    // 창이 내려오는 동안(lead)은 노드가 꺼져 있고, 내려온 뒤 켜짐 → 꺼짐 → 켜짐 순으로 두 번 깜빡이고 켜진 채 머문다(픽셀 아트의 칸 단위 깜빡임).
    // 머무름(holdSeconds)은 창이 뜬 시점부터 센다. 올라가는 움직임 자체는 UiSlideIn(닫힘)이 맡고 여기서는 올라가기 시작할 때만 알린다.
    public static class ArrivalNodeProgress {
        public const float BlinkStepSeconds = 0.1f;
        public const float LiftFlickerSeconds = 0.04f;

        public static ArrivalNodeFrame At(float elapsedSeconds, float holdSeconds, float leadSeconds) {
            var liftDue = holdSeconds <= 0f || elapsedSeconds >= holdSeconds;
            return new ArrivalNodeFrame(NodeLit(elapsedSeconds, leadSeconds), liftDue);
        }

        // lead 전: 꺼짐 / 0..1칸: 켜짐 / 1..2칸: 꺼짐 / 그 뒤: 켜진 채 유지
        public static bool NodeLit(float elapsedSeconds, float leadSeconds) {
            var since = elapsedSeconds - Math.Max(0f, leadSeconds);
            if (since < 0f) return false;
            var step = (int)Math.Floor(since / BlinkStepSeconds);
            return step != 1;
        }

        // 올라가는 동안 창이 보이는가. 칸 단위로 번갈아 깜빡이며 사라진다(첫 칸은 보인다).
        public static bool LiftVisible(float liftElapsedSeconds) {
            if (liftElapsedSeconds < 0f) return true;
            var step = (int)Math.Floor(liftElapsedSeconds / LiftFlickerSeconds);
            return step % 2 == 0;
        }

        // 건너뛰기 허용 시점은 클리어 창과 같은 규칙을 쓴다.
        public static bool CanSkip(float elapsedSeconds, float armSeconds) =>
            ClearNodeProgress.CanSkip(elapsedSeconds, armSeconds);
    }
}

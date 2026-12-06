using System.Collections.Generic;

namespace LDY.Flow.Core {
    public enum NextStageReason {
        Advance, // 같은 월드의 다음 스테이지로 이어 간다
        NotInCatalog, // 카탈로그에 없는 씬
        LastStage, // 카탈로그 맨 끝(뒤에 보이는 칸이 없다)
        NextWorld, // 다음 칸이 다른 월드(= 이 월드의 마지막을 깼다)
        NextNotReady, // 다음 칸이 아직 만들어지지 않았다
        NextLocked // 다음 칸이 해금되지 않았다
    }

    public readonly struct NextStageDecision {
        public NextStageDecision(NextStageReason reason, int nextIndex) {
            Reason = reason;
            NextIndex = nextIndex;
        }

        public NextStageReason Reason { get; }

        // 이어 갈 칸의 번호. 이어 가지 않으면 -1.
        public int NextIndex { get; }

        public bool Advances => Reason == NextStageReason.Advance;
    }

    // 클리어 직후 다음 스테이지로 이어 갈지 선택 화면으로 돌아갈지. 엔진을 모른다.
    // progress에는 방금 클리어한 기록이 이미 들어 있어야 한다(다음 칸 해금 여부를 그걸로 읽는다).
    // 월드가 바뀌는 칸은 이어 가지 않는다: 새 월드는 선택 화면에서 폴더가 열리는 것이 보이는 지점이고,
    // 튜토리얼(T)로 바로 던져 넣는 것보다 플레이어가 월드를 고르는 쪽이 안전하다.
    public static class NextStageRule {
        public static NextStageDecision Decide(IReadOnlyList<StageSlot> slots, int clearedIndex,
            ProgressModel progress) {
            if (clearedIndex < 0 || clearedIndex >= slots.Count)
                return new NextStageDecision(NextStageReason.NotInCatalog, -1);

            var next = NextShown(slots, clearedIndex);
            if (next < 0) return new NextStageDecision(NextStageReason.LastStage, -1);
            if (slots[next].World != slots[clearedIndex].World)
                return new NextStageDecision(NextStageReason.NextWorld, -1);

            switch (UnlockPolicy.StatusOf(slots, next, progress)) {
                case StageStatus.Open:
                case StageStatus.Cleared:
                    return new NextStageDecision(NextStageReason.Advance, next);
                case StageStatus.NotReady:
                    return new NextStageDecision(NextStageReason.NextNotReady, -1);
                default:
                    return new NextStageDecision(NextStageReason.NextLocked, -1);
            }
        }

        // 카탈로그의 마지막 칸(뒤에 보이는 칸이 없다)인가. 엔딩 진입 판정용이라 자동 이동 설정과 상관없이 쓴다.
        public static bool IsFinal(IReadOnlyList<StageSlot> slots, int index) =>
            index >= 0 && index < slots.Count && NextShown(slots, index) < 0;

        // 숨긴 칸은 없는 것처럼 건너뛴 바로 다음 칸. 없으면 -1.
        public static int NextShown(IReadOnlyList<StageSlot> slots, int index) {
            for (var i = index + 1; i < slots.Count; i++)
                if (!slots[i].IsHidden)
                    return i;
            return -1;
        }
    }
}

using System.Collections.Generic;

namespace LDY.Flow.Core {
    public enum NextStageReason {
        Advance, // 같은 월드 다음 스테이지로
        NotInCatalog,
        LastStage, // 카탈로그 맨 끝(뒤에 보이는 칸 없음)
        NextWorld, // 다음 칸이 다른 월드 = 이 월드 마지막 클리어
        NextNotReady, // 다음 칸 미완성
        NextLocked // 다음 칸 미해금
    }

    public readonly struct NextStageDecision {
        public NextStageDecision(NextStageReason reason, int nextIndex) {
            Reason = reason;
            NextIndex = nextIndex;
        }

        public NextStageReason Reason { get; }

        // 이어 가지 않으면 -1
        public int NextIndex { get; }

        public bool Advances => Reason == NextStageReason.Advance;
    }

    // 클리어 직후 다음 스테이지로 이어 갈지, 선택 화면 복귀할지. 엔진 의존 없음
    // progress에 방금 클리어 기록이 이미 들어 있어야 함(다음 칸 해금 여부 판단용)
    // 월드가 바뀌는 칸은 이어 가지 않음: 새 월드는 선택 화면에서 폴더 열리는 걸 보여 줄 지점이고,
    // 튜토리얼(T)로 바로 던지는 것보다 플레이어가 직접 고르는 쪽이 안전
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

        // 엔딩 진입 판정용이라 자동 이동 설정과 무관
        public static bool IsFinal(IReadOnlyList<StageSlot> slots, int index) =>
            index >= 0 && index < slots.Count && NextShown(slots, index) < 0;

        // 숨긴 칸은 건너뜀. 없으면 -1
        public static int NextShown(IReadOnlyList<StageSlot> slots, int index) {
            for (var i = index + 1; i < slots.Count; i++)
                if (!slots[i].IsHidden)
                    return i;
            return -1;
        }
    }
}

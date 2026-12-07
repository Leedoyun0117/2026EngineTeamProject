using System.Collections.Generic;

namespace LDY.Flow.Core {
    // 순서 1-T, 1-1 … 1-5, 2-T …. 앞 칸 클리어 시 다음 칸 해금, 월드 끝(5) 클리어 시 다음 월드 튜토리얼 해금
    // 미완성 칸은 클리어 불가라 뒤 칸은 막힌 채 유지. 숨긴 칸은 없는 것처럼 건너뜀
    public static class UnlockPolicy {
        public static StageStatus StatusOf(IReadOnlyList<StageSlot> slots, int index, ProgressModel progress) {
            var slot = slots[index];
            if (slot.IsHidden) return StageStatus.Hidden;
            if (!slot.IsReady) return StageStatus.NotReady;
            if (progress.IsCleared(slot.Id)) return StageStatus.Cleared;
            return IsUnlocked(slots, index, progress) ? StageStatus.Open : StageStatus.Locked;
        }

        public static StageStatus[] Evaluate(IReadOnlyList<StageSlot> slots, ProgressModel progress) {
            var result = new StageStatus[slots.Count];
            for (var i = 0; i < slots.Count; i++) result[i] = StatusOf(slots, i, progress);
            return result;
        }

        public static bool IsUnlocked(IReadOnlyList<StageSlot> slots, int index, ProgressModel progress) {
            var previous = PreviousShown(slots, index);
            if (previous < 0) return true;
            return progress.IsForcedUnlocked(slots[index].Id) || progress.IsCleared(slots[previous].Id);
        }

        // 막힌 칸을 열기 위해 먼저 깨야 하는 바로 앞(보이는) 칸. 없으면 null
        public static string PrerequisiteOf(IReadOnlyList<StageSlot> slots, int index) {
            var previous = PreviousShown(slots, index);
            return previous < 0 ? null : slots[previous].Id;
        }

        public static int PreviousShown(IReadOnlyList<StageSlot> slots, int index) {
            for (var i = index - 1; i >= 0; i--)
                if (!slots[i].IsHidden)
                    return i;
            return -1;
        }
    }
}

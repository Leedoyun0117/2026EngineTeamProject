using System;
using System.Linq;

namespace LDY.Flow.Core {
    // Dry Run 출력용 한 줄 요약.
    public static class ProgressSummary {
        public static string Describe(ProgressModel progress) {
            var cleared = progress.Records.Where(p => p.Value.Cleared).Select(p => p.Key)
                .OrderBy(id => id, StringComparer.Ordinal).ToList();
            var forced = progress.ForcedUnlocks.OrderBy(id => id, StringComparer.Ordinal).ToList();
            return $"클리어 {cleared.Count}개 [{string.Join(", ", cleared)}], 강제 해금 {forced.Count}개 [{string.Join(", ", forced)}]";
        }
    }
}

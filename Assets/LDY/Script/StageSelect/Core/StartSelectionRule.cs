using System.Collections.Generic;
using LDY.Flow.Core;

namespace LDY.StageSelect.Core {
    // 선택 화면에 들어왔을 때 처음 선택되는 파일.
    // 방금 클리어로 열린 다음 파일 → 방금 클리어한 파일 → 가장 앞의 미완료(열림) 파일 → 숨기지 않은 첫 파일. 비어 있으면 -1.
    public static class StartSelectionRule {
        public static int Pick(IReadOnlyList<string> ids, IReadOnlyList<StageStatus> statuses, string justClearedId) {
            if (ids.Count == 0) return -1;
            var count = System.Math.Min(ids.Count, statuses.Count);
            if (!string.IsNullOrEmpty(justClearedId))
                for (var i = 0; i < count; i++) {
                    if (ids[i] != justClearedId) continue;
                    var next = NextShown(statuses, i);
                    return next >= 0 && statuses[next] == StageStatus.Open ? next : i;
                }

            for (var i = 0; i < count; i++)
                if (statuses[i] == StageStatus.Open)
                    return i;

            for (var i = 0; i < count; i++)
                if (statuses[i] != StageStatus.Hidden)
                    return i;
            return 0;
        }

        private static int NextShown(IReadOnlyList<StageStatus> statuses, int index) {
            for (var i = index + 1; i < statuses.Count; i++)
                if (statuses[i] != StageStatus.Hidden)
                    return i;
            return -1;
        }
    }
}

using System.Collections.Generic;
using System.Linq;

namespace LDY.Flow.Core {
    // 탐색은 에디터 쪽, 여기선 판정만
    public readonly struct StageSceneFacts {
        public StageSceneFacts(string id, bool found, int goals, bool hasStart) {
            Id = id;
            Found = found;
            Goals = goals;
            HasStart = hasStart;
        }

        public string Id { get; }
        public bool Found { get; }
        public int Goals { get; }
        public bool HasStart { get; }
    }

    // 시연 흐름(선택 → 스테이지 → 클리어 → 선택)이 끊기는 원인 탐색. 빈 목록이면 문제 없음
    public static class StageLinkAudit {
        // 보이는 Ready 칸의 씬이 Build Settings에 켜져 있어야 빌드에서도 열림
        public static List<string> MissingFromBuild(IEnumerable<(string Id, string ScenePath)> shownReady,
            ICollection<string> enabledBuildScenes) =>
            shownReady.Where(s => string.IsNullOrEmpty(s.ScenePath) || !enabledBuildScenes.Contains(s.ScenePath))
                .Select(s => $"{s.Id}: Build Settings에 없음 ({(string.IsNullOrEmpty(s.ScenePath) ? "씬 경로 없음" : s.ScenePath)})")
                .ToList();

        // 숨기지 않은 미완성 칸은 클리어 불가라 뒤 칸이 전부 막힘. 마지막 칸이면 무관
        public static List<string> ChainBreaks(IReadOnlyList<StageSlot> slots) {
            var problems = new List<string>();
            var lastShown = -1;
            for (var i = slots.Count - 1; i >= 0 && lastShown < 0; i--)
                if (!slots[i].IsHidden) lastShown = i;

            for (var i = 0; i < lastShown; i++)
                if (!slots[i].IsHidden && !slots[i].IsReady)
                    problems.Add($"{slots[i].Id}: 숨기지 않았는데 준비 안 됨, 뒤 칸이 열리지 않는다");
            return problems;
        }

        public static List<string> MissingMarkers(IEnumerable<StageSceneFacts> facts) {
            var problems = new List<string>();
            foreach (var f in facts) {
                if (!f.Found) {
                    problems.Add($"{f.Id}: 씬 또는 루트를 찾지 못함");
                    continue;
                }

                if (f.Goals < 1) problems.Add($"{f.Id}: Goal 없음 (클리어 기록·복귀 안 됨)");
                if (!f.HasStart) problems.Add($"{f.Id}: Start 없음 (플레이어가 씬 배치 위치에서 시작)");
            }

            return problems;
        }
    }
}

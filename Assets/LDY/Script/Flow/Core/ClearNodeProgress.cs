using System;

namespace LDY.Flow.Core {
    // 노드 이동 연출의 한 순간. 엔진 의존 없음
    public readonly struct ClearNodeFrame {
        public ClearNodeFrame(int filledCells, int dotCell, bool nextLit, bool timeShown, bool finished) {
            FilledCells = filledCells;
            DotCell = dotCell;
            NextLit = nextLit;
            TimeShown = timeShown;
            Finished = finished;
        }

        // 연결선에서 이미 지나간 칸 수(0..cells)
        public int FilledCells { get; }

        // 이동 중이 아니면 -1
        public int DotCell { get; }

        // 점 도착 후 다음 노드 점등 여부
        public bool NextLit { get; }

        // 창 정착 + 방금 깬 노드 점등 후 한 박자 뒤에 표시
        public bool TimeShown { get; }

        public bool Finished { get; }
    }

    // 시간 배분: 앞 머무름(창 등장 + 방금 깬 노드 점등) → 점 칸 단위 이동(+클리어 시간 표시)
    // → 도착 후 머무름(다음 노드 점등). 칸 단위로만 움직여서 도트 특유의 끊기는 느낌
    // 전체가 길어져도 앞·뒤 머무름은 한계까지만 늘고 나머지는 전부 점 이동에 배정
    // (1.3초·2.5초 모두 칸당 0.15초 이상 머물도록 앞·뒤 한계 설정)
    public static class ClearNodeProgress {
        public const float LeadFraction = 0.2f;
        public const float TailFraction = 0.25f;
        public const float MinLeadSeconds = 0.25f;
        public const float MaxLeadSeconds = 0.5f;
        public const float MinTailSeconds = 0.4f;
        public const float MaxTailSeconds = 0.8f;

        // 전체가 아주 짧아도 이동 구간이 40%는 남게
        private const float MaxEdgeShare = 0.3f;

        public static float LeadSeconds(float totalSeconds) => Edge(totalSeconds, LeadFraction, MinLeadSeconds, MaxLeadSeconds);

        public static float TailSeconds(float totalSeconds) => Edge(totalSeconds, TailFraction, MinTailSeconds, MaxTailSeconds);

        private static float Edge(float total, float fraction, float min, float max) {
            if (total <= 0f) return 0f;
            var value = Math.Max(min, Math.Min(max, total * fraction));
            return Math.Min(value, total * MaxEdgeShare);
        }

        public static ClearNodeFrame At(float elapsedSeconds, float totalSeconds, int cells) {
            cells = Math.Max(1, cells);
            if (totalSeconds <= 0f || elapsedSeconds >= totalSeconds)
                return new ClearNodeFrame(cells, -1, true, true, true);

            var elapsed = Math.Max(0f, elapsedSeconds);
            var lead = LeadSeconds(totalSeconds);
            var travelSeconds = totalSeconds - lead - TailSeconds(totalSeconds);
            var timeShown = elapsed >= lead;
            var travel = (elapsed - lead) / travelSeconds;
            if (travel <= 0f) return new ClearNodeFrame(0, -1, false, timeShown, false);
            if (travel >= 1f) return new ClearNodeFrame(cells, -1, true, true, false);

            var filled = Math.Min(cells, (int)Math.Floor(travel * cells));
            return new ClearNodeFrame(filled, filled, false, true, false);
        }

        // 시작 직후 잠깐은 스킵 무시 - 골 닿을 때 눌려 있던 Space 등으로 바로 스킵되는 것 방지
        public static bool CanSkip(float elapsedSeconds, float armSeconds) => elapsedSeconds >= Math.Max(0f, armSeconds);
    }
}

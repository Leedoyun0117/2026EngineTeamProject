using System;

namespace LDY.Flow.Core {
    // 노드 이동 연출의 한 순간. 엔진을 모른다.
    public readonly struct ClearNodeFrame {
        public ClearNodeFrame(int filledCells, int dotCell, bool nextLit, bool timeShown, bool finished) {
            FilledCells = filledCells;
            DotCell = dotCell;
            NextLit = nextLit;
            TimeShown = timeShown;
            Finished = finished;
        }

        // 두 노드 사이 연결선에서 이미 지나간 칸 수(0..cells)
        public int FilledCells { get; }

        // 지금 점이 있는 칸. 이동 중이 아니면 -1
        public int DotCell { get; }

        // 다음 노드가 켜졌는가(점이 도착한 뒤)
        public bool NextLit { get; }

        // 클리어 시간이 보이는가(창이 자리 잡고 방금 깬 노드가 켜진 한 박자 뒤)
        public bool TimeShown { get; }

        public bool Finished { get; }
    }

    // 노드 이동 연출의 시간 배분: 앞 머무름(창이 내려오고 방금 깬 노드가 켜져 있다) → 점이 칸 단위로 이동(+클리어 시간 표시)
    // → 도착 후 머무름(다음 노드가 켜져 있다). 칸 단위로만 움직여서 픽셀 아트의 끊기는 느낌을 낸다.
    // 전체가 길어져도 앞·뒤 머무름은 한계 안에서만 늘어나고 남는 시간은 모두 점 이동이 가져간다.
    // (1.3초와 2.5초 모두 점이 한 칸당 0.15초 이상 머무르도록 앞·뒤 한계를 둔다.)
    public static class ClearNodeProgress {
        public const float LeadFraction = 0.2f;
        public const float TailFraction = 0.25f;
        public const float MinLeadSeconds = 0.25f;
        public const float MaxLeadSeconds = 0.5f;
        public const float MinTailSeconds = 0.4f;
        public const float MaxTailSeconds = 0.8f;

        // 너무 짧은 전체 시간에서도 이동 구간이 전체의 40%는 남도록 한다.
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

        // 건너뛰기 키는 연출이 시작한 직후 잠깐은 무시한다(골에 닿던 순간 눌려 있던 Space 등이 바로 건너뛰지 않게).
        public static bool CanSkip(float elapsedSeconds, float armSeconds) => elapsedSeconds >= Math.Max(0f, armSeconds);
    }
}

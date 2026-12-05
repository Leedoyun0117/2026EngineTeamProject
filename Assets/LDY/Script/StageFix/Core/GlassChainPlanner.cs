using System;
using System.Collections.Generic;

namespace LDY.StageFix.Core {
    public readonly struct CellPos {
        public CellPos(float x, float y) {
            X = x;
            Y = y;
        }

        public float X { get; }
        public float Y { get; }
    }

    public readonly struct ChainStep {
        public ChainStep(int index, int hops, float delay) {
            Index = index;
            Hops = hops;
            Delay = delay;
        }

        public int Index { get; }
        public int Hops { get; }
        public float Delay { get; }
    }

    // 유리 바닥 연쇄 파괴 계획. 깨진 칸에서 같은 줄로 이어진 칸을 가까운 순서로 정한다.
    // 이어짐: 같은 줄(세로 차이 rowTolerance 이내)에서 가로 간격이 한 칸(pitch) 이내. 한 칸이라도 비면 거기서 끊긴다.
    // 지연: 깨진 칸에서 몇 칸째인지(hops) x interval. 좌우로 동시에 퍼진다.
    public static class GlassChainPlanner {
        public const float DefaultInterval = 0.04f;

        public static List<ChainStep> Plan(IReadOnlyList<CellPos> cells, int brokenIndex, float pitch, float rowTolerance, float interval) {
            var steps = new List<ChainStep>();
            if (cells == null || brokenIndex < 0 || brokenIndex >= cells.Count || pitch <= 0f)
                return steps;

            var hops = new int[cells.Count];
            for (var i = 0; i < hops.Length; i++)
                hops[i] = -1;

            hops[brokenIndex] = 0;
            var queue = new Queue<int>();
            queue.Enqueue(brokenIndex);
            var reach = pitch * 1.05f;
            while (queue.Count > 0) {
                var current = queue.Dequeue();
                for (var other = 0; other < cells.Count; other++) {
                    if (hops[other] >= 0)
                        continue;
                    if (Math.Abs(cells[other].Y - cells[current].Y) > rowTolerance)
                        continue;
                    if (Math.Abs(cells[other].X - cells[current].X) > reach)
                        continue;

                    hops[other] = hops[current] + 1;
                    queue.Enqueue(other);
                }
            }

            for (var i = 0; i < cells.Count; i++)
                if (i != brokenIndex && hops[i] > 0)
                    steps.Add(new ChainStep(i, hops[i], hops[i] * Math.Max(0f, interval)));

            var origin = cells[brokenIndex];
            steps.Sort((a, b) => {
                var byHops = a.Hops.CompareTo(b.Hops);
                if (byHops != 0)
                    return byHops;
                var da = Math.Abs(cells[a.Index].X - origin.X);
                var db = Math.Abs(cells[b.Index].X - origin.X);
                var byDistance = da.CompareTo(db);
                return byDistance != 0 ? byDistance : a.Index.CompareTo(b.Index);
            });
            return steps;
        }
    }
}

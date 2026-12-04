using System.Collections.Generic;

namespace LDY.SignalWire.Core {
    // 서로 maxGap 안에 붙어 있는 대상 상자를 하나로 묶는다(블록 수십 개에 선이 수십 줄 생기는 것을 막는다).
    public static class WireClusters {
        public static List<WireBox> Merge(IReadOnlyList<WireBox> boxes, float maxGap) {
            var work = new List<WireBox>(boxes);
            var merged = true;
            while (merged) {
                merged = false;
                for (var i = 0; i < work.Count && !merged; i++) {
                    for (var j = i + 1; j < work.Count; j++) {
                        if (work[i].GapTo(work[j]) > maxGap) continue;
                        work[i] = work[i].Union(work[j]);
                        work.RemoveAt(j);
                        merged = true;
                        break;
                    }
                }
            }

            return work;
        }
    }
}

using System.Collections.Generic;

namespace LDY.SignalWire.Core {
    // id는 오브젝트 구분용 정수(런타임에선 InstanceID)
    public sealed class RelayTargets {
        public readonly IReadOnlyList<int> Hide;
        public readonly IReadOnlyList<int> Show;

        public RelayTargets(IReadOnlyList<int> hide, IReadOnlyList<int> show) {
            Hide = hide ?? new int[0];
            Show = show ?? new int[0];
        }
    }

    // 소스의 직접 대상(door 목록) → 실제로 그릴 대상
    // - 중계 오브젝트는 Hide/Show 묶음으로 펼침(중계가 중계를 가리켜도 한 번씩만)
    // - blocked(소스가 안 여는 문) 제외
    // - door·중계로 두 번 나와도 한 번만. 순서는 처음 나온 순
    public static class WireTargetExpander {
        public static List<int> Expand(IReadOnlyList<int> direct, IReadOnlyDictionary<int, RelayTargets> relays,
            ISet<int> blocked, out int relaysExpanded, out int blockedRemoved) {
            var result = new List<int>();
            var seen = new HashSet<int>();
            var visitedRelays = new HashSet<int>();
            var expanded = 0;
            var removed = 0;

            void Add(int id) {
                if (relays != null && relays.TryGetValue(id, out var relay)) {
                    if (!visitedRelays.Add(id)) return;
                    expanded++;
                    foreach (var h in relay.Hide) Add(h);
                    foreach (var s in relay.Show) Add(s);
                    return;
                }

                if (blocked != null && blocked.Contains(id)) {
                    removed++;
                    return;
                }

                if (seen.Add(id)) result.Add(id);
            }

            if (direct != null)
                foreach (var id in direct) Add(id);
            relaysExpanded = expanded;
            blockedRemoved = removed;
            return result;
        }
    }
}

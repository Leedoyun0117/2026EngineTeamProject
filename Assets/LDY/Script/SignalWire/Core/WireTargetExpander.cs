using System.Collections.Generic;

namespace LDY.SignalWire.Core {
    // 중계(SignalRelay)가 끄고 켜는 묶음 목록. id는 오브젝트를 구분하는 정수(런타임에서는 InstanceID).
    public sealed class RelayTargets {
        public readonly IReadOnlyList<int> Hide;
        public readonly IReadOnlyList<int> Show;

        public RelayTargets(IReadOnlyList<int> hide, IReadOnlyList<int> show) {
            Hide = hide ?? new int[0];
            Show = show ?? new int[0];
        }
    }

    // 소스의 직접 대상(door 목록)을 실제로 그릴 대상으로 바꾼다.
    // - 중계 오브젝트는 그것이 끄는 묶음(Hide)과 켜는 묶음(Show)으로 펼친다(중계가 중계를 가리켜도 한 번씩만 펼친다).
    // - blocked(소스가 열지 않는 문)는 뺀다.
    // - 같은 대상이 door와 중계로 두 번 나와도 한 번만 남긴다. 순서는 처음 나온 순서.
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

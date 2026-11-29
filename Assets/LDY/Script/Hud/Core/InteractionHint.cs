using System.Collections.Generic;

namespace LDY.Hud.Core {
    // 태영 CanIf 이름 -> HUD 능력. CanIf에 HUD 아이콘이 없는 값은 대응하지 않는다.
    public static class CanIfMap {
        private static readonly Dictionary<string, AbilityId> Table = new Dictionary<string, AbilityId> {
            { "CanStop", AbilityId.Pause },
            { "CanCut", AbilityId.Cut },
            { "CanDrag", AbilityId.Drag },
            { "CanOpacity", AbilityId.Alpha },
            { "CanResize", AbilityId.Zoom }
        };

        public static IReadOnlyDictionary<string, AbilityId> Entries => Table;

        public static AbilityId Resolve(string canIfName) =>
            canIfName != null && Table.TryGetValue(canIfName, out var id) ? id : AbilityId.None;
    }

    public readonly struct HintIcon {
        public HintIcon(AbilityId id, bool lit) {
            Id = id;
            Lit = lit;
        }

        public AbilityId Id { get; }
        public bool Lit { get; }
    }

    public readonly struct HintDisplay {
        public HintDisplay(IReadOnlyList<HintIcon> icons, bool showAbsorb) {
            Icons = icons;
            ShowAbsorb = showAbsorb;
        }

        public IReadOnlyList<HintIcon> Icons { get; }
        public bool ShowAbsorb { get; }
        public bool IsEmpty => (Icons == null || Icons.Count == 0) && !ShowAbsorb;
    }

    // 대상이 받는 능력 아이콘과 흡수 문구를 정한다. 지금 들고 있는 능력과 같은 아이콘만 밝게(Lit).
    public static class InteractionHintResolver {
        public static HintDisplay Resolve(IReadOnlyList<AbilityId> usable, bool absorbable, AbilitySlotState held,
            bool showAbsorb = true) {
            var icons = new List<HintIcon>();
            if (usable != null) {
                foreach (var id in usable) {
                    if (id == AbilityId.None || Contains(icons, id))
                        continue;
                    icons.Add(new HintIcon(id, held.IsMapped && held.Id == id));
                }
            }

            icons.Sort((a, b) => a.Id.CompareTo(b.Id));
            return new HintDisplay(icons, absorbable && showAbsorb);
        }

        private static bool Contains(List<HintIcon> icons, AbilityId id) {
            foreach (var icon in icons)
                if (icon.Id == id)
                    return true;
            return false;
        }
    }

    public readonly struct HintCandidate {
        public HintCandidate(int id, float sqrDistance) {
            Id = id;
            SqrDistance = sqrDistance;
        }

        public int Id { get; }
        public float SqrDistance { get; }
    }

    // 표시할 대상 하나. R로 고른 대상이 후보에 있으면 그것, 없으면 반경 안에서 가장 가까운 것. 없으면 -1.
    public static class HintTargetPicker {
        public const int NoSelection = 0;

        public static int Pick(IReadOnlyList<HintCandidate> candidates, int selectedId, float maxDistance) {
            if (candidates == null)
                return -1;

            var limit = maxDistance * maxDistance;
            var best = -1;
            for (var i = 0; i < candidates.Count; i++) {
                if (selectedId != NoSelection && candidates[i].Id == selectedId)
                    return i;
                if (candidates[i].SqrDistance <= limit && (best < 0 || candidates[i].SqrDistance < candidates[best].SqrDistance))
                    best = i;
            }

            return best;
        }
    }
}

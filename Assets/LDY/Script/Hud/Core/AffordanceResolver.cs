namespace LDY.Hud.Core {
    public readonly struct AffordanceInput {
        public AffordanceInput(AbilityId objectAbility, bool absorbable, AbilitySlotState held, bool selected) {
            ObjectAbility = objectAbility;
            Absorbable = absorbable;
            Held = held;
            Selected = selected;
        }

        public AbilityId ObjectAbility { get; }
        public bool Absorbable { get; }
        public AbilitySlotState Held { get; }
        public bool Selected { get; }
    }

    public readonly struct AffordanceState {
        public AffordanceState(bool outline, AbilityId badge, bool badgeStrong, bool absorbKey) {
            Outline = outline;
            Badge = badge;
            BadgeStrong = badgeStrong;
            AbsorbKey = absorbKey;
        }

        public bool Outline { get; }
        public AbilityId Badge { get; }
        public bool BadgeStrong { get; }
        public bool AbsorbKey { get; }
        public bool HasBadge => Badge != AbilityId.None;
        public bool IsEmpty => !Outline && !HasBadge && !AbsorbKey;
    }

    // 오브젝트 능력 x 든 능력 x 선택 상태 -> 어떤 표시를 켤지.
    // 잘림(Cut)은 항상 약하게, 들고 있으면 강하게. 나머지 능력은 그 능력을 들고 있을 때만 강하게.
    // [E]는 빈 손일 때만(들고 있으면 흡수가 막힌다). 선택 테두리는 R로 고른 대상.
    public static class AffordanceResolver {
        public static AffordanceState Resolve(AffordanceInput input) {
            var heldMatches = input.Held.IsMapped && input.Held.Id == input.ObjectAbility;
            var badge = AbilityId.None;
            var strong = false;
            if (input.ObjectAbility == AbilityId.Cut) {
                badge = AbilityId.Cut;
                strong = heldMatches;
            }
            else if (input.ObjectAbility != AbilityId.None && heldMatches) {
                badge = input.ObjectAbility;
                strong = true;
            }

            var absorbKey = input.Absorbable && !input.Held.HasAbility;
            var outline = input.Selected && input.Held.HasAbility;
            return new AffordanceState(outline, badge, strong, absorbKey);
        }
    }
}

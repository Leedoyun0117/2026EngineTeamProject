using LDY.Hud.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public class AffordanceResolverTests {
        private static AffordanceState Resolve(AbilityId obj, bool absorbable, AbilitySlotState held, bool selected = false) =>
            AffordanceResolver.Resolve(new AffordanceInput(obj, absorbable, held, selected));

        [Test]
        public void CutIsAlwaysVisibleButWeakUntilHeld() {
            var weak = Resolve(AbilityId.Cut, false, AbilitySlotState.Empty);
            Assert.AreEqual(AbilityId.Cut, weak.Badge);
            Assert.IsFalse(weak.BadgeStrong);

            var other = Resolve(AbilityId.Cut, false, AbilitySlotState.Of(AbilityId.Drag));
            Assert.AreEqual(AbilityId.Cut, other.Badge);
            Assert.IsFalse(other.BadgeStrong);

            Assert.IsTrue(Resolve(AbilityId.Cut, false, AbilitySlotState.Of(AbilityId.Cut)).BadgeStrong);
        }

        [TestCase(AbilityId.Zoom)]
        [TestCase(AbilityId.Drag)]
        [TestCase(AbilityId.Pause)]
        [TestCase(AbilityId.Alpha)]
        public void OtherAbilitiesShowOnlyWhenHeld(AbilityId ability) {
            Assert.IsFalse(Resolve(ability, false, AbilitySlotState.Empty).HasBadge);
            Assert.IsFalse(Resolve(ability, false, AbilitySlotState.Of(AbilityId.Cut)).HasBadge);

            var held = Resolve(ability, false, AbilitySlotState.Of(ability));
            Assert.AreEqual(ability, held.Badge);
            Assert.IsTrue(held.BadgeStrong);
        }

        [Test]
        public void AbsorbKeyOnlyWithEmptyHand() {
            Assert.IsTrue(Resolve(AbilityId.None, true, AbilitySlotState.Empty).AbsorbKey);
            Assert.IsFalse(Resolve(AbilityId.None, true, AbilitySlotState.Of(AbilityId.Cut)).AbsorbKey);
            Assert.IsFalse(Resolve(AbilityId.None, false, AbilitySlotState.Empty).AbsorbKey);
        }

        [Test]
        public void OutlineNeedsSelectionAndAnAbility() {
            Assert.IsTrue(Resolve(AbilityId.Drag, false, AbilitySlotState.Of(AbilityId.Drag), true).Outline);
            Assert.IsFalse(Resolve(AbilityId.Drag, false, AbilitySlotState.Of(AbilityId.Drag)).Outline);
            Assert.IsFalse(Resolve(AbilityId.Drag, false, AbilitySlotState.Empty, true).Outline);
        }

        [Test]
        public void UnmappedHeldAbilityShowsNoBadgeButStillBlocksAbsorb() {
            var state = Resolve(AbilityId.Drag, true, AbilitySlotState.Unmapped("ReSize"));
            Assert.IsFalse(state.HasBadge);
            Assert.IsFalse(state.AbsorbKey);
        }

        [Test]
        public void PlainObjectIsEmpty() =>
            Assert.IsTrue(Resolve(AbilityId.None, false, AbilitySlotState.Of(AbilityId.Cut)).IsEmpty);
    }
}

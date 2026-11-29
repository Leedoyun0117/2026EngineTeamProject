using System.Collections.Generic;
using System.Linq;
using LDY.Hud.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public class InteractionHintTests {
        [TestCase("CanCut", AbilityId.Cut)]
        [TestCase("CanStop", AbilityId.Pause)]
        [TestCase("CanResize", AbilityId.Zoom)]
        [TestCase("CanDrag", AbilityId.Drag)]
        [TestCase("CanOpacity", AbilityId.Alpha)]
        [TestCase("Unknown", AbilityId.None)]
        [TestCase(null, AbilityId.None)]
        public void MapsCanIfToAbility(string name, AbilityId expected) =>
            Assert.AreEqual(expected, CanIfMap.Resolve(name));

        [Test]
        public void HeldAbilityIsLitOthersDim() {
            var display = InteractionHintResolver.Resolve(new[] { AbilityId.Drag, AbilityId.Cut }, false,
                AbilitySlotState.Of(AbilityId.Cut));

            Assert.AreEqual(new[] { AbilityId.Cut, AbilityId.Drag }, display.Icons.Select(i => i.Id).ToArray());
            Assert.IsTrue(display.Icons[0].Lit);
            Assert.IsFalse(display.Icons[1].Lit);
        }

        [Test]
        public void NothingHeldMeansAllDim() {
            var display = InteractionHintResolver.Resolve(new[] { AbilityId.Cut }, false, AbilitySlotState.Empty);
            Assert.IsFalse(display.Icons[0].Lit);
        }

        [Test]
        public void UnmappedHeldAbilityLightsNothing() {
            var display = InteractionHintResolver.Resolve(new[] { AbilityId.Cut }, false, AbilitySlotState.Unmapped("ReSize"));
            Assert.IsFalse(display.Icons[0].Lit);
        }

        [Test]
        public void DuplicatesAndNoneAreDropped() {
            var display = InteractionHintResolver.Resolve(new[] { AbilityId.Cut, AbilityId.None, AbilityId.Cut }, false,
                AbilitySlotState.Empty);
            Assert.AreEqual(1, display.Icons.Count);
        }

        [Test]
        public void AbsorbTextFollowsAbsorbableAndToggle() {
            Assert.IsTrue(InteractionHintResolver.Resolve(null, true, AbilitySlotState.Empty).ShowAbsorb);
            Assert.IsFalse(InteractionHintResolver.Resolve(null, true, AbilitySlotState.Empty, false).ShowAbsorb);
            Assert.IsFalse(InteractionHintResolver.Resolve(null, false, AbilitySlotState.Empty).ShowAbsorb);
        }

        [Test]
        public void EmptyWhenNothingToShow() =>
            Assert.IsTrue(InteractionHintResolver.Resolve(new List<AbilityId>(), false, AbilitySlotState.Empty).IsEmpty);

        [Test]
        public void PicksNearestWithinRange() {
            var candidates = new[] { new HintCandidate(1, 9f), new HintCandidate(2, 4f), new HintCandidate(3, 100f) };
            Assert.AreEqual(1, HintTargetPicker.Pick(candidates, HintTargetPicker.NoSelection, 5f));
        }

        [Test]
        public void NothingWhenAllTooFar() {
            var candidates = new[] { new HintCandidate(1, 100f) };
            Assert.AreEqual(-1, HintTargetPicker.Pick(candidates, HintTargetPicker.NoSelection, 5f));
        }

        [Test]
        public void SelectedTargetWinsEvenIfFarther() {
            var candidates = new[] { new HintCandidate(1, 1f), new HintCandidate(2, 400f) };
            Assert.AreEqual(1, HintTargetPicker.Pick(candidates, 2, 5f));
        }

        [Test]
        public void MissingSelectionFallsBackToNearest() {
            var candidates = new[] { new HintCandidate(1, 1f) };
            Assert.AreEqual(0, HintTargetPicker.Pick(candidates, 99, 5f));
        }
    }
}

using System.Collections.Generic;
using LDY.Hud.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public class AbilityCueTests {
        [TestCase("CanStop", AbilityId.Pause)]
        [TestCase("CanCut", AbilityId.Cut)]
        [TestCase("CanDrag", AbilityId.Drag)]
        [TestCase("CanOpacity", AbilityId.Alpha)]
        [TestCase("CanResize", AbilityId.Zoom)]
        public void EachCanIfShowsOnlyForItsAbility(string canIf, AbilityId ability) {
            var objectAbility = CanIfMap.Resolve(canIf);
            Assert.AreEqual(ability, objectAbility);
            Assert.IsTrue(AbilityCueRules.Resolve(objectAbility, AbilitySlotState.Of(ability), true, false).Visible);

            foreach (var other in new[] { AbilityId.Pause, AbilityId.Cut, AbilityId.Drag, AbilityId.Alpha, AbilityId.Zoom, AbilityId.Copy }) {
                if (other == ability)
                    continue;
                Assert.IsFalse(AbilityCueRules.Resolve(objectAbility, AbilitySlotState.Of(other), true, false).Visible, other.ToString());
            }

            Assert.IsFalse(AbilityCueRules.Resolve(objectAbility, AbilitySlotState.Empty, true, false).Visible);
            Assert.IsFalse(AbilityCueRules.Resolve(objectAbility, AbilitySlotState.Unmapped("X"), true, false).Visible);
        }

        [Test]
        public void OutOfRangeIsDimmedInRangeIsNot() {
            var held = AbilitySlotState.Of(AbilityId.Cut);
            Assert.IsFalse(AbilityCueRules.Resolve(AbilityId.Cut, held, true, false).Dimmed);
            Assert.IsTrue(AbilityCueRules.Resolve(AbilityId.Cut, held, false, false).Dimmed);
        }

        [Test]
        public void SelectedIsThickWithKey() {
            var held = AbilitySlotState.Of(AbilityId.Pause);
            var normal = AbilityCueRules.Resolve(AbilityId.Pause, held, true, false);
            Assert.IsFalse(normal.Thick);
            Assert.IsFalse(normal.ShowKey);

            var selected = AbilityCueRules.Resolve(AbilityId.Pause, held, false, true);
            Assert.IsTrue(selected.Thick);
            Assert.IsTrue(selected.ShowKey);
            Assert.IsTrue(selected.Dimmed);
        }

        [Test]
        public void ChangingOrLosingAbilitySwitchesTargetsImmediately() {
            var cut = AbilityCueRules.Resolve(AbilityId.Cut, AbilitySlotState.Of(AbilityId.Cut), true, false);
            var afterSwitch = AbilityCueRules.Resolve(AbilityId.Cut, AbilitySlotState.Of(AbilityId.Pause), true, false);
            var afterDrop = AbilityCueRules.Resolve(AbilityId.Cut, AbilitySlotState.Empty, true, false);
            Assert.IsTrue(cut.Visible);
            Assert.IsFalse(afterSwitch.Visible);
            Assert.IsFalse(afterDrop.Visible);
        }

        [Test]
        public void OnlyTargetAbilitiesNeedScanning() {
            Assert.IsTrue(AbilityCueRules.HasTargets(AbilitySlotState.Of(AbilityId.Drag)));
            Assert.IsFalse(AbilityCueRules.HasTargets(AbilitySlotState.Of(AbilityId.Copy)));
            Assert.IsFalse(AbilityCueRules.HasTargets(AbilitySlotState.Of(AbilityId.Tab)));
            Assert.IsFalse(AbilityCueRules.HasTargets(AbilitySlotState.Empty));
        }

        [TestCase(AbilityId.Drag, true, AbilityId.None, true)]
        [TestCase(AbilityId.Drag, false, AbilityId.Drag, false)]
        [TestCase(AbilityId.Drag, true, AbilityId.Cut, true)]
        [TestCase(AbilityId.Cut, true, AbilityId.None, false)]
        [TestCase(AbilityId.Cut, false, AbilityId.Cut, true)]
        [TestCase(AbilityId.Zoom, false, AbilityId.Pause, false)]
        [TestCase(AbilityId.None, true, AbilityId.None, false)]
        public void TargetsFollowTheSkillsOwnComponentCheck(AbilityId held, bool hasDragObj, AbilityId canIf, bool expected) {
            Assert.AreEqual(expected, CueTargetRule.Matches(held, hasDragObj, canIf));
        }

        [Test]
        public void BlinkChangesBrightnessOverPeriod() {
            Assert.AreEqual(1f, CuePulse.Brightness(0f, 0.8f, 0.5f), 1e-4f);
            Assert.AreEqual(0.5f, CuePulse.Brightness(0.4f, 0.8f, 0.5f), 1e-4f);
            Assert.AreEqual(1f, CuePulse.Brightness(0.8f, 0.8f, 0.5f), 1e-4f);
        }

        [Test]
        public void BobStaysInWholePixelsWithinAmplitude() {
            var seen = new HashSet<int>();
            for (var t = 0f; t < 2f; t += 0.01f) {
                var bob = CuePulse.Bob(t, 1.4f, 2);
                Assert.That(bob, Is.InRange(0, 2));
                seen.Add(bob);
            }

            CollectionAssert.AreEquivalent(new[] { 0, 1, 2 }, seen);
        }

        [TestCase(1f, 1f)]
        [TestCase(2f, 1f)]
        [TestCase(3f, 1f)]
        [TestCase(2.5f, 0.8f)]
        [TestCase(0.75f, 1f / 0.75f)]
        public void IntegerScaleRoundsDown(float canvas, float expectedLocal) {
            Assert.AreEqual(expectedLocal, IntegerScale.LocalScale(canvas), 1e-4f);
        }
    }

    public class AbilityAcquireTests {
        private static readonly AcquireTimings Timings = new AcquireTimings(0.08f, 0.25f, 2, 4, 1.5f);

        [Test]
        public void NewAbilityRunsStepsInOrder() {
            var sequence = new AcquireSequence(Timings, AcquireKind.New);
            var order = new List<AcquireStep> { sequence.Current };
            for (var i = 0; i < 1000 && !sequence.IsDone; i++)
                if (sequence.Tick(0.01f))
                    order.Add(sequence.Current);

            CollectionAssert.AreEqual(new[] { AcquireStep.HitStop, AcquireStep.Fly, AcquireStep.SlotFlash, AcquireStep.Banner, AcquireStep.Done }, order);
        }

        [Test]
        public void StepLengthsMatchTimings() {
            var sequence = new AcquireSequence(Timings, AcquireKind.New);
            Assert.IsFalse(sequence.Tick(0.07f));
            Assert.IsTrue(sequence.Tick(0.02f));
            Assert.AreEqual(AcquireStep.Fly, sequence.Current);
            Assert.IsFalse(sequence.Tick(0.2f));
            Assert.AreEqual(0.8f, sequence.Progress, 1e-4f);
            Assert.IsTrue(sequence.Tick(0.06f));
            Assert.AreEqual(AcquireStep.SlotFlash, sequence.Current);
            for (var frame = 1; frame < 4; frame++)
                Assert.IsFalse(sequence.Tick(0.001f), "frame " + frame);
            Assert.IsTrue(sequence.Tick(0.001f));
            Assert.AreEqual(AcquireStep.Banner, sequence.Current);
            Assert.IsFalse(sequence.Tick(1.4f));
            Assert.IsTrue(sequence.Tick(0.2f));
            Assert.IsTrue(sequence.IsDone);
        }

        [Test]
        public void DuplicateOnlyFlashesSlot() {
            var sequence = new AcquireSequence(Timings, AcquireKind.Duplicate);
            CollectionAssert.AreEqual(new[] { AcquireStep.SlotFlash }, sequence.Steps);
            Assert.AreEqual(AcquireStep.SlotFlash, sequence.Current);
        }

        [Test]
        public void ZeroHitStopIsSkipped() {
            var sequence = new AcquireSequence(new AcquireTimings(0f, 0.25f, 2, 4, 1.5f), AcquireKind.New);
            Assert.AreEqual(AcquireStep.Fly, sequence.Current);
        }

        [Test]
        public void JudgeNewDuplicateAndNothing() {
            var cut = AbilitySlotState.Of(AbilityId.Cut);
            Assert.AreEqual(AcquireKind.New, AcquireJudge.Judge(true, cut, true, AbilityId.Cut));
            Assert.AreEqual(AcquireKind.None, AcquireJudge.Judge(true, AbilitySlotState.Empty, false, AbilityId.None));
            Assert.AreEqual(AcquireKind.Duplicate, AcquireJudge.Judge(false, cut, true, AbilityId.Cut));
            Assert.AreEqual(AcquireKind.None, AcquireJudge.Judge(false, cut, true, AbilityId.Pause));
            Assert.AreEqual(AcquireKind.None, AcquireJudge.Judge(false, cut, false, AbilityId.Cut));
            Assert.AreEqual(AcquireKind.None, AcquireJudge.Judge(false, AbilitySlotState.Empty, true, AbilityId.Cut));
        }

        [Test]
        public void FlightGoesThroughPlayerOnWholePixels() {
            var from = new HudPoint(0f, 0f);
            var via = new HudPoint(10.4f, 0f);
            var to = new HudPoint(10.4f, 10f);
            var start = FlightPath.At(0f, from, via, to);
            var middle = FlightPath.At(0.5f, from, via, to);
            var end = FlightPath.At(1f, from, via, to);
            Assert.AreEqual(0f, start.X);
            Assert.AreEqual(10f, middle.X);
            Assert.AreEqual(0f, middle.Y);
            Assert.AreEqual(10f, end.X);
            Assert.AreEqual(10f, end.Y);
            for (var t = 0f; t <= 1f; t += 0.05f) {
                var p = FlightPath.At(t, from, via, to);
                Assert.AreEqual(System.Math.Round(p.X), p.X);
                Assert.AreEqual(System.Math.Round(p.Y), p.Y);
            }
        }

        [Test]
        public void FlightScaleStepsFromTwoToOne() {
            Assert.AreEqual(2, FlightPath.ScaleAt(0f));
            Assert.AreEqual(2, FlightPath.ScaleAt(0.49f));
            Assert.AreEqual(1, FlightPath.ScaleAt(0.5f));
            Assert.AreEqual(1, FlightPath.ScaleAt(1f));
        }

        [Test]
        public void HitStopInsideAltPauseKeepsGamePaused() {
            var ledger = new FreezeLedger();
            var alt = new object();
            var hitStop = new object();
            var scale = ledger.Hold(hitStop, 1f);
            scale = ledger.Hold(alt, scale);
            scale = ledger.Release(hitStop, scale);
            Assert.AreEqual(0f, scale);
            scale = ledger.Release(alt, scale);
            Assert.AreEqual(1f, scale);
        }

        [Test]
        public void AltReleasedDuringHitStopRestoresOriginalScaleAtTheEnd() {
            var ledger = new FreezeLedger();
            var alt = new object();
            var hitStop = new object();
            var scale = ledger.Hold(alt, 0.5f);
            scale = ledger.Hold(hitStop, scale);
            scale = ledger.Release(alt, scale);
            Assert.AreEqual(0f, scale);
            Assert.AreEqual(0.5f, ledger.Release(hitStop, scale));
        }

        [Test]
        public void ReleasingUnknownOwnerChangesNothing() {
            var ledger = new FreezeLedger();
            Assert.AreEqual(0.7f, ledger.Release(new object(), 0.7f));
            Assert.IsFalse(ledger.IsFrozen);
        }
    }
}

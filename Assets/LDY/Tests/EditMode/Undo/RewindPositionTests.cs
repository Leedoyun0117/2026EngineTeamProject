using LDY.Rewind;
using NUnit.Framework;

namespace LDY.Tests {
    public class SafeSpotBufferTests {
        [Test]
        public void NewestIsIndexZeroAndOldestIsDroppedWhenFull() {
            var buffer = new SafeSpotBuffer(3);
            for (var i = 1; i <= 5; i++) buffer.Add(new SafeSpot(i, i, 0));
            Assert.AreEqual(3, buffer.Count);
            Assert.AreEqual(5f, buffer.Get(0).Time);
            Assert.AreEqual(4f, buffer.Get(1).Time);
            Assert.AreEqual(3f, buffer.Get(2).Time);
        }

        [Test]
        public void GetOutOfRangeThrows() {
            var buffer = new SafeSpotBuffer(3);
            buffer.Add(new SafeSpot(1, 0, 0));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => buffer.Get(1));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => buffer.Get(-1));
        }

        [Test]
        public void ClearAndResetToLeaveTheRightEntries() {
            var buffer = new SafeSpotBuffer(4);
            buffer.Add(new SafeSpot(1, 0, 0));
            buffer.Add(new SafeSpot(2, 0, 0));
            buffer.ResetTo(new SafeSpot(9, 3, 4));
            Assert.AreEqual(1, buffer.Count);
            Assert.AreEqual(9f, buffer.Get(0).Time);
            buffer.Clear();
            Assert.AreEqual(0, buffer.Count);
        }

        [Test]
        public void CapacityCoversTheHistoryLength() {
            var t = RewindTuning.Default;
            Assert.GreaterOrEqual(t.Capacity * t.SampleInterval, t.HistorySeconds);
        }
    }

    public class SafeSpotRulesTests {
        private static SpotFacts Facts(bool grounded = true, bool overlapping = false, bool moving = false, bool dynamicGround = false,
            bool hazard = false, bool alt = false, bool dying = false, bool locked = false, bool frozen = false, bool hanging = false) =>
            new SpotFacts(grounded, overlapping, moving, dynamicGround, hazard, alt, dying, locked, frozen, hanging);

        [Test]
        public void SafeGroundIsRecorded() => Assert.IsTrue(SafeSpotRules.CanRecord(RewindTuning.Default, Facts()));

        [Test]
        public void EachUnsafeFactBlocksRecording() {
            var t = RewindTuning.Default;
            Assert.IsFalse(SafeSpotRules.CanRecord(t, Facts(grounded: false)));
            Assert.IsFalse(SafeSpotRules.CanRecord(t, Facts(overlapping: true)));
            Assert.IsFalse(SafeSpotRules.CanRecord(t, Facts(moving: true)));
            Assert.IsFalse(SafeSpotRules.CanRecord(t, Facts(dynamicGround: true)));
            Assert.IsFalse(SafeSpotRules.CanRecord(t, Facts(hazard: true)));
            Assert.IsFalse(SafeSpotRules.CanRecord(t, Facts(alt: true)));
            Assert.IsFalse(SafeSpotRules.CanRecord(t, Facts(dying: true)));
            Assert.IsFalse(SafeSpotRules.CanRecord(t, Facts(locked: true)));
            Assert.IsFalse(SafeSpotRules.CanRecord(t, Facts(frozen: true)));
            Assert.IsFalse(SafeSpotRules.CanRecord(t, Facts(hanging: true)));
        }

        [Test]
        public void TuningFlagsTurnConditionsOff() {
            var t = RewindTuning.Default;
            t.RequireGrounded = false;
            t.RejectMovingGround = false;
            Assert.IsTrue(SafeSpotRules.CanRecord(t, Facts(grounded: false, moving: true)));
            Assert.IsFalse(SafeSpotRules.CanRecord(t, Facts(alt: true))); // Alt·사망·잠금·정지는 끌 수 없다
        }
    }

    public class SafeSpotSelectorTests {
        private static SafeSpotBuffer Filled(params SafeSpot[] oldestFirst) {
            var buffer = new SafeSpotBuffer(32);
            foreach (var spot in oldestFirst) buffer.Add(spot);
            return buffer;
        }

        [Test]
        public void PicksTheNewestSpotInsideTheTimeWindowThatIsFarEnough() {
            // now = 10. 나이: 9(너무 오래됨), 2.5(조건 충족), 2.0(조건 충족, 더 최근), 0.5(너무 최근)
            var buffer = Filled(new SafeSpot(1, 0, 0), new SafeSpot(7.5f, 5, 0), new SafeSpot(8f, 8, 0), new SafeSpot(9.5f, 9, 0));
            var result = SafeSpotSelector.Pick(buffer, 10f, 20f, 0f, RewindTuning.Default, null, out var chosen);
            Assert.AreEqual(PickResult.Found, result);
            Assert.AreEqual(8f, chosen.X);
        }

        [Test]
        public void SkipsSpotsCloserThanMinDistance() {
            var buffer = Filled(new SafeSpot(7.5f, 0, 0), new SafeSpot(8f, 19.5f, 0));
            var result = SafeSpotSelector.Pick(buffer, 10f, 20f, 0f, RewindTuning.Default, null, out var chosen);
            Assert.AreEqual(PickResult.Found, result);
            Assert.AreEqual(0f, chosen.X);
        }

        [Test]
        public void AllTooCloseReportsTooClose() {
            var buffer = Filled(new SafeSpot(8f, 19.9f, 0));
            Assert.AreEqual(PickResult.TooClose,
                SafeSpotSelector.Pick(buffer, 10f, 20f, 0f, RewindTuning.Default, null, out _));
        }

        [Test]
        public void EmptyOrOutOfWindowReportsNoHistory() {
            Assert.AreEqual(PickResult.NoHistory,
                SafeSpotSelector.Pick(new SafeSpotBuffer(4), 10f, 0f, 0f, RewindTuning.Default, null, out _));
            var tooNew = Filled(new SafeSpot(9.5f, 5, 0));
            Assert.AreEqual(PickResult.NoHistory, SafeSpotSelector.Pick(tooNew, 10f, 0f, 0f, RewindTuning.Default, null, out _));
            var tooOld = Filled(new SafeSpot(1f, 5, 0));
            Assert.AreEqual(PickResult.NoHistory, SafeSpotSelector.Pick(tooOld, 10f, 0f, 0f, RewindTuning.Default, null, out _));
        }

        [Test]
        public void BlockedDestinationsFallToTheNextCandidate() {
            var buffer = Filled(new SafeSpot(7.5f, 5, 0), new SafeSpot(8f, 8, 0));
            var result = SafeSpotSelector.Pick(buffer, 10f, 20f, 0f, RewindTuning.Default, spot => spot.X < 6f, out var chosen);
            Assert.AreEqual(PickResult.Found, result);
            Assert.AreEqual(5f, chosen.X);
        }

        [Test]
        public void AllBlockedReportsBlocked() {
            var buffer = Filled(new SafeSpot(7.5f, 5, 0), new SafeSpot(8f, 8, 0));
            Assert.AreEqual(PickResult.Blocked,
                SafeSpotSelector.Pick(buffer, 10f, 20f, 0f, RewindTuning.Default, spot => false, out _));
        }

        [Test]
        public void ResettingToTheDestinationStopsChainingFurtherBack() {
            var buffer = Filled(new SafeSpot(6f, 0, 0), new SafeSpot(7.5f, 5, 0));
            SafeSpotSelector.Pick(buffer, 10f, 20f, 0f, RewindTuning.Default, null, out var chosen);
            buffer.ResetTo(new SafeSpot(10f, chosen.X, chosen.Y));
            // 바로 다시 눌러도(2초 뒤) 도착 지점뿐이고 현재 위치와 같아 더 과거로 가지 않는다
            Assert.AreEqual(PickResult.NoHistory,
                SafeSpotSelector.Pick(buffer, 10.2f, chosen.X, chosen.Y, RewindTuning.Default, null, out _));
            Assert.AreEqual(PickResult.TooClose,
                SafeSpotSelector.Pick(buffer, 12f, chosen.X, chosen.Y, RewindTuning.Default, null, out _));
        }
    }

    public class RewindCooldownAndGateTests {
        [Test]
        public void CooldownBlocksUntilItElapses() {
            var cooldown = new RewindCooldown();
            Assert.IsTrue(cooldown.Ready(0f));
            cooldown.Use(10f, 0.5f);
            Assert.IsFalse(cooldown.Ready(10.2f));
            Assert.IsTrue(cooldown.Ready(10.5f));
            cooldown.Use(10.5f, 0.5f);
            cooldown.Reset();
            Assert.IsTrue(cooldown.Ready(10.6f));
        }

        [Test]
        public void SamplerFiresOnIntervalAndRecoversFromTimeGoingBack() {
            var sampler = new SafeSpotSampler();
            Assert.IsTrue(sampler.Due(0f, 0.1f));
            sampler.Mark(0f);
            Assert.IsFalse(sampler.Due(0.05f, 0.1f));
            Assert.IsTrue(sampler.Due(0.1f, 0.1f));
            sampler.Mark(5f);
            Assert.IsTrue(sampler.Due(0.5f, 0.1f)); // 시간이 되감겼다(씬 전환)
        }

        [Test]
        public void GateReportsTheFirstBlockInPriorityOrder() {
            Assert.AreEqual(RewindBlock.None, RewindGate.Evaluate(new RewindContext(true, false, false, false, false, false)));
            Assert.AreEqual(RewindBlock.NoPlayer, RewindGate.Evaluate(new RewindContext(false, true, true, true, true, true)));
            Assert.AreEqual(RewindBlock.Menu, RewindGate.Evaluate(new RewindContext(true, true, true, true, true, true)));
            Assert.AreEqual(RewindBlock.Busy, RewindGate.Evaluate(new RewindContext(true, false, true, true, true, true)));
            Assert.AreEqual(RewindBlock.Dying, RewindGate.Evaluate(new RewindContext(true, false, false, true, true, true)));
            Assert.AreEqual(RewindBlock.InputLocked, RewindGate.Evaluate(new RewindContext(true, false, false, true, false, true)));
            Assert.AreEqual(RewindBlock.Frozen, RewindGate.Evaluate(new RewindContext(true, false, false, false, false, true)));
        }

        [Test]
        public void MenuBusyAndNoPlayerAreSilentOthersMakeASound() {
            Assert.IsFalse(RewindGate.FeedbackFor(RewindBlock.NoPlayer).Sound);
            Assert.IsFalse(RewindGate.FeedbackFor(RewindBlock.Menu).Sound);
            Assert.IsFalse(RewindGate.FeedbackFor(RewindBlock.Busy).Sound);
            Assert.IsTrue(RewindGate.FeedbackFor(RewindBlock.Dying).Sound);
            Assert.IsTrue(RewindGate.FeedbackFor(RewindBlock.InputLocked).Sound);
            Assert.IsNotEmpty(RewindGate.FeedbackFor(RewindBlock.Frozen).Toast);
        }

        [Test]
        public void EveryFailedPickHasAMessage() {
            foreach (var result in new[] { PickResult.NoHistory, PickResult.TooClose, PickResult.Blocked })
                Assert.IsNotEmpty(RewindGate.MessageFor(result), result.ToString());
        }
    }
}

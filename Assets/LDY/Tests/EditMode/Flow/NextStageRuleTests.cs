using LDY.Flow.Core;
using NUnit.Framework;
using static LDY.Tests.Flow.FlowTestSlots;

namespace LDY.Tests.Flow {
    public class NextStageRuleTests {
        private StageSlot[] _slots;
        private ProgressModel _progress;

        [SetUp]
        public void SetUp() {
            _slots = PlannedReadiness(); // 3-5는 미정(준비 안 됨)
            _progress = new ProgressModel();
        }

        private NextStageDecision Decide(string id) => NextStageRule.Decide(_slots, IndexOf(_slots, id), _progress);

        // 실제 흐름처럼 방금 깬 기록을 먼저 넣고 판정한다
        private NextStageDecision ClearThenDecide(string id) {
            ClearUpTo(_progress, _slots, id);
            return Decide(id);
        }

        [Test]
        public void MidWorldClearAdvancesToTheNextSlot() {
            var decision = ClearThenDecide("1-2");

            Assert.IsTrue(decision.Advances);
            Assert.AreEqual(NextStageReason.Advance, decision.Reason);
            Assert.AreEqual("1-3", _slots[decision.NextIndex].Id);
        }

        [Test]
        public void TutorialAdvancesToStageOne() {
            Assert.AreEqual("1-1", _slots[ClearThenDecide("1-T").NextIndex].Id);
        }

        [Test]
        public void WorldLastStageReturnsToSelectEvenThoughTheNextWorldOpens() {
            var decision = ClearThenDecide("1-5");

            Assert.IsFalse(decision.Advances);
            Assert.AreEqual(NextStageReason.NextWorld, decision.Reason);
            Assert.AreEqual(-1, decision.NextIndex);
            Assert.AreEqual(StageStatus.Open, UnlockPolicy.StatusOf(_slots, IndexOf(_slots, "2-T"), _progress));
        }

        [Test]
        public void UnlockedNextButNotReadyReturnsToSelect() {
            // 3-4 다음 3-5는 기획 미정이라 준비 안 됨
            var decision = ClearThenDecide("3-4");

            Assert.AreEqual(NextStageReason.NextNotReady, decision.Reason);
            Assert.IsFalse(decision.Advances);
        }

        [Test]
        public void LockedNextReturnsToSelect() {
            // 기록 없이(= 건너뛰기로 들어온 상황) 판정하면 다음 칸은 막혀 있다
            var decision = Decide("1-2");

            Assert.AreEqual(NextStageReason.NextLocked, decision.Reason);
            Assert.IsFalse(decision.Advances);
        }

        [Test]
        public void ForcedUnlockedNextAdvances() {
            _progress.ForceUnlock("1-3");

            Assert.IsTrue(Decide("1-2").Advances);
        }

        [Test]
        public void AlreadyClearedNextStillAdvances() {
            ClearUpTo(_progress, _slots, "1-4");

            Assert.IsTrue(Decide("1-2").Advances);
        }

        [Test]
        public void LastSlotOfCatalogReturnsToSelect() {
            var decision = NextStageRule.Decide(_slots, _slots.Length - 1, _progress);

            Assert.AreEqual(NextStageReason.LastStage, decision.Reason);
        }

        [Test]
        public void OnlyTheLastSlotIsFinal() {
            Assert.IsTrue(NextStageRule.IsFinal(_slots, _slots.Length - 1));
            Assert.IsFalse(NextStageRule.IsFinal(_slots, _slots.Length - 2));
            Assert.IsFalse(NextStageRule.IsFinal(_slots, IndexOf(_slots, "1-5")));
        }

        [Test]
        public void SlotBeforeHiddenTailIsFinal() {
            var last = _slots[_slots.Length - 1].Id;
            _slots = WithHidden(PlannedReadiness(), last);

            Assert.IsTrue(NextStageRule.IsFinal(_slots, _slots.Length - 2));
        }

        [Test]
        public void OutsideTheCatalogIsNotFinal() {
            Assert.IsFalse(NextStageRule.IsFinal(_slots, -1));
            Assert.IsFalse(NextStageRule.IsFinal(_slots, _slots.Length));
        }

        [Test]
        public void SceneOutsideTheCatalogReturnsToSelect() {
            Assert.AreEqual(NextStageReason.NotInCatalog, NextStageRule.Decide(_slots, -1, _progress).Reason);
            Assert.AreEqual(NextStageReason.NotInCatalog,
                NextStageRule.Decide(_slots, _slots.Length, _progress).Reason);
        }

        [Test]
        public void HiddenSlotsAreSkipped() {
            _slots = WithHidden(PlannedReadiness(), "1-3");
            var decision = ClearThenDecide("1-2");

            Assert.IsTrue(decision.Advances);
            Assert.AreEqual("1-4", _slots[decision.NextIndex].Id);
        }

        [Test]
        public void HiddenSlotsAtTheEndOfTheWorldStillMeanNextWorld() {
            _slots = WithHidden(PlannedReadiness(), "1-5");

            Assert.AreEqual(NextStageReason.NextWorld, ClearThenDecide("1-4").Reason);
        }
    }
}

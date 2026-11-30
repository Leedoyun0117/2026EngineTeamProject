using LDY.Flow.Core;
using NUnit.Framework;
using static LDY.Tests.Flow.FlowTestSlots;

namespace LDY.Tests.Flow {
    // 현재 데이터 모양: 1-T·1-6·2-T·3-T 숨김, 나머지 Ready.
    public class HiddenSlotTests {
        private StageSlot[] _slots;
        private ProgressModel _progress;

        [SetUp]
        public void SetUp() {
            _slots = WithHidden(FromPlan(_ => true), "1-T", "1-6", "2-T", "3-T");
            _progress = new ProgressModel();
        }

        private StageStatus Status(string id) => UnlockPolicy.StatusOf(_slots, IndexOf(_slots, id), _progress);

        [Test]
        public void HiddenSlotReportsHidden() {
            Assert.AreEqual(StageStatus.Hidden, Status("1-T"));
            Assert.AreEqual(StageStatus.Hidden, Status("2-T"));
        }

        [Test]
        public void FirstShownSlotIsOpenWhenFirstSlotIsHidden() {
            Assert.AreEqual(StageStatus.Open, Status("1-1"));
            Assert.AreEqual(StageStatus.Locked, Status("1-2"));
        }

        [Test]
        public void ClearingLastShownOfWorldOpensNextWorldAcrossHiddenSlots() {
            ClearUpTo(_progress, _slots, "1-4");
            Assert.AreEqual(StageStatus.Locked, Status("2-1"));

            _progress.RecordClear("1-5", 5d);
            Assert.AreEqual(StageStatus.Open, Status("2-1"));
        }

        [Test]
        public void WholeChainCanBeCompleted() {
            for (var i = 0; i < _slots.Length; i++) {
                if (_slots[i].IsHidden) continue;
                Assert.AreEqual(StageStatus.Open, UnlockPolicy.StatusOf(_slots, i, _progress), _slots[i].Id);
                _progress.RecordClear(_slots[i].Id, 5d);
            }
        }

        [Test]
        public void PrerequisiteSkipsHidden() {
            Assert.IsNull(UnlockPolicy.PrerequisiteOf(_slots, IndexOf(_slots, "1-1")));
            Assert.AreEqual("1-5", UnlockPolicy.PrerequisiteOf(_slots, IndexOf(_slots, "2-1")));
            Assert.AreEqual("2-6", UnlockPolicy.PrerequisiteOf(_slots, IndexOf(_slots, "3-1")));
        }

        [Test]
        public void NotReadyStillBlocksEvenWithHiddenAround() {
            _slots = WithHidden(FromPlan(e => e.Id != "2-1"), "1-T", "1-6", "2-T", "3-T");
            ClearUpTo(_progress, _slots, "1-5");

            Assert.AreEqual(StageStatus.NotReady, Status("2-1"));
            Assert.AreEqual(StageStatus.Locked, Status("2-2"));
        }

        [Test]
        public void StaleRecordOfHiddenSlotDoesNotUnlockNext() {
            _progress.RecordClear("1-6", 5d);
            _progress.RecordClear("2-T", 5d);

            Assert.AreEqual(StageStatus.Locked, Status("2-1"));
        }

        [Test]
        public void ProgressOfHiddenAndUnknownIdsSurvivesRoundTrip() {
            _progress.RecordClear("1-T", 3d);
            _progress.RecordClear("1-6", 4d);
            _progress.RecordClear("9-9", 5d);
            _progress.ForceUnlock("2-T");

            var loaded = ProgressJson.Read(ProgressJson.Write(_progress));

            Assert.IsTrue(loaded.IsCleared("1-T"));
            Assert.IsTrue(loaded.IsCleared("1-6"));
            Assert.IsTrue(loaded.IsCleared("9-9"));
            Assert.IsTrue(loaded.IsForcedUnlocked("2-T"));
            Assert.AreEqual(StageStatus.Open, UnlockPolicy.StatusOf(_slots, IndexOf(_slots, "1-1"), loaded));
            Assert.AreEqual(StageStatus.Locked, UnlockPolicy.StatusOf(_slots, IndexOf(_slots, "1-2"), loaded));
        }

        [Test]
        public void ExistingProgressFileStillLoads() {
            const string json = "{\"version\":1,\"stages\":[{\"id\":\"1-T\",\"cleared\":true,\"best\":12.5}," +
                                "{\"id\":\"1-1\",\"cleared\":true}],\"unlocked\":[]}";
            var loaded = ProgressJson.Read(json);

            Assert.AreEqual(StageStatus.Cleared, UnlockPolicy.StatusOf(_slots, IndexOf(_slots, "1-1"), loaded));
            Assert.AreEqual(StageStatus.Open, UnlockPolicy.StatusOf(_slots, IndexOf(_slots, "1-2"), loaded));
        }

        // 2-2를 숨기기로 정해도 사슬이 이어지는지: 2-1 클리어로 2-3이 열린다.
        [Test]
        public void HidingTwoTwoKeepsChainCompletable() {
            _slots = WithHidden(FromPlan(_ => true), "1-T", "1-6", "2-T", "3-T", "2-2");

            Assert.AreEqual(StageStatus.Hidden, Status("2-2"));
            Assert.AreEqual("2-1", UnlockPolicy.PrerequisiteOf(_slots, IndexOf(_slots, "2-3")));
            CollectionAssert.IsEmpty(StageLinkAudit.ChainBreaks(_slots));
            WholeChainCanBeCompleted();
        }

        // 2-2가 Normal이지만 준비가 안 되면 2-3부터 막힌다. 이 경우 시연 전에 숨기거나 씬을 연결해야 한다.
        [Test]
        public void NotReadyTwoTwoIsReportedAsChainBreak() {
            _slots = WithHidden(FromPlan(e => e.Id != "2-2"), "1-T", "1-6", "2-T", "3-T");

            var problems = StageLinkAudit.ChainBreaks(_slots);

            Assert.AreEqual(1, problems.Count);
            StringAssert.StartsWith("2-2:", problems[0]);
        }

        [Test]
        public void ForcedUnlockOfEveryIdOpensEveryShownSlot() {
            foreach (var slot in _slots) _progress.ForceUnlock(slot.Id);

            for (var i = 0; i < _slots.Length; i++)
                if (!_slots[i].IsHidden)
                    Assert.AreEqual(StageStatus.Open, UnlockPolicy.StatusOf(_slots, i, _progress), _slots[i].Id);
        }
    }
}

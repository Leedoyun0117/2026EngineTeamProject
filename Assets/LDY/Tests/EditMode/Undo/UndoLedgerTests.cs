using LDY.Undo.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public class UndoLedgerTests {
        private static UndoEntry Entry(UndoKind kind, UndoOutcome outcome, System.Action onRun = null) =>
            new UndoEntry(kind, 1, 0f, () => {
                onRun?.Invoke();
                return outcome;
            });

        [Test]
        public void EmptyLedgerDeniesAsNothingToUndo() {
            var result = new UndoLedger().TryUndo();
            Assert.IsFalse(result.Succeeded);
            Assert.AreEqual(UndoDenial.NothingToUndo, result.Denial);
        }

        [Test]
        public void SuccessRunsRevertOnceAndClears() {
            var ledger = new UndoLedger();
            var runs = 0;
            ledger.Record(Entry(UndoKind.Scale, UndoOutcome.Done, () => runs++));
            Assert.IsTrue(ledger.TryUndo().Succeeded);
            Assert.AreEqual(1, runs);
            Assert.IsFalse(ledger.HasEntry);
            Assert.AreEqual(UndoDenial.NothingToUndo, ledger.TryUndo().Denial);
        }

        [Test]
        public void NewRecordOverwritesTheOldOne() {
            var ledger = new UndoLedger();
            var first = 0;
            var second = 0;
            ledger.Record(Entry(UndoKind.Scale, UndoOutcome.Done, () => first++));
            ledger.Record(Entry(UndoKind.Opacity, UndoOutcome.Done, () => second++));
            ledger.TryUndo();
            Assert.AreEqual(0, first);
            Assert.AreEqual(1, second);
        }

        [Test]
        public void OverlapDeniesButKeepsTheEntry() {
            var ledger = new UndoLedger();
            ledger.Record(Entry(UndoKind.Scale, UndoOutcome.Overlap));
            Assert.AreEqual(UndoDenial.Overlap, ledger.TryUndo().Denial);
            Assert.IsTrue(ledger.HasEntry);
        }

        [Test]
        public void TargetGoneAndStaleDropTheEntry() {
            var gone = new UndoLedger();
            gone.Record(Entry(UndoKind.Opacity, UndoOutcome.TargetGone));
            Assert.AreEqual(UndoDenial.TargetGone, gone.TryUndo().Denial);
            Assert.IsFalse(gone.HasEntry);

            var stale = new UndoLedger();
            stale.Record(Entry(UndoKind.Stop, UndoOutcome.Stale));
            Assert.AreEqual(UndoDenial.Stale, stale.TryUndo().Denial);
            Assert.IsFalse(stale.HasEntry);
        }

        [Test]
        public void ThrowingRevertIsDeniedAndDropped() {
            var ledger = new UndoLedger();
            ledger.Record(new UndoEntry(UndoKind.Scale, 1, 0f, () => throw new System.InvalidOperationException()));
            Assert.AreEqual(UndoDenial.TargetGone, ledger.TryUndo().Denial);
            Assert.IsFalse(ledger.HasEntry);
        }

        [Test]
        public void MarkerDeniesAsIrreversibleAndReplacesTheEntry() {
            var ledger = new UndoLedger();
            var runs = 0;
            ledger.Record(Entry(UndoKind.Scale, UndoOutcome.Done, () => runs++));
            ledger.MarkIrreversible(UndoKind.Cut);
            var result = ledger.TryUndo();
            Assert.AreEqual(UndoDenial.Irreversible, result.Denial);
            Assert.AreEqual(0, runs);
            Assert.IsTrue(ledger.HasEntry); // 표시는 다음 기록 전까지 남는다
        }

        [Test]
        public void RecordAfterMarkerWorksAgain() {
            var ledger = new UndoLedger();
            ledger.MarkIrreversible(UndoKind.Drag);
            ledger.Record(Entry(UndoKind.Opacity, UndoOutcome.Done));
            Assert.IsTrue(ledger.TryUndo().Succeeded);
        }

        [Test]
        public void MarkerRejectsReversibleKindsAndRecordRejectsMarkers() {
            var ledger = new UndoLedger();
            ledger.MarkIrreversible(UndoKind.Scale);
            Assert.IsFalse(ledger.HasEntry);
            ledger.Record(new UndoEntry(UndoKind.Cut, 0, 0f, () => UndoOutcome.Done));
            Assert.IsFalse(ledger.HasEntry);
            ledger.Record(new UndoEntry(UndoKind.Scale, 0, 0f, null));
            Assert.IsFalse(ledger.HasEntry);
        }

        [Test]
        public void SkillChangeInvalidatesScaleOpacityAndStop() {
            foreach (var kind in new[] { UndoKind.Scale, UndoKind.Opacity, UndoKind.Stop }) {
                var ledger = new UndoLedger();
                ledger.Record(Entry(kind, UndoOutcome.Done));
                ledger.OnSkillChanged(false);
                Assert.IsFalse(ledger.HasEntry, kind.ToString());
            }
        }

        [Test]
        public void DiscardSurvivesItsOwnDropButNotANewSkill() {
            var ledger = new UndoLedger();
            ledger.Record(Entry(UndoKind.Discard, UndoOutcome.Done));
            ledger.OnSkillChanged(false);
            Assert.IsTrue(ledger.HasEntry);
            ledger.OnSkillChanged(true);
            Assert.IsFalse(ledger.HasEntry);
        }

        [Test]
        public void SkillChangeKeepsIrreversibleMarker() {
            var ledger = new UndoLedger();
            ledger.MarkIrreversible(UndoKind.Absorb);
            ledger.OnSkillChanged(true);
            Assert.AreEqual(UndoDenial.Irreversible, ledger.TryUndo().Denial);
        }

        [Test]
        public void ClearForgetsEverything() {
            var ledger = new UndoLedger();
            ledger.Record(Entry(UndoKind.Scale, UndoOutcome.Done));
            ledger.Clear();
            Assert.AreEqual(UndoDenial.NothingToUndo, ledger.TryUndo().Denial);
        }

        [Test]
        public void RevertThatClearsTheLedgerDuringRunIsStillSuccess() {
            var ledger = new UndoLedger();
            ledger.Record(Entry(UndoKind.Discard, UndoOutcome.Done, () => ledger.OnSkillChanged(true)));
            Assert.IsTrue(ledger.TryUndo().Succeeded);
            Assert.IsFalse(ledger.HasEntry);
        }
    }

    public class UndoRulesTests {
        private static UndoContext Ok() => new UndoContext(true, true, true, false, false, false, false);

        [Test]
        public void GateAllowsTheNormalCase() => Assert.IsTrue(UndoInputGate.Allows(Ok()));

        [Test]
        public void GateBlocksEachBlockedState() {
            Assert.IsFalse(UndoInputGate.Allows(new UndoContext(false, true, true, false, false, false, false)));
            Assert.IsFalse(UndoInputGate.Allows(new UndoContext(true, false, true, false, false, false, false)));
            Assert.IsFalse(UndoInputGate.Allows(new UndoContext(true, true, false, false, false, false, false)));
            Assert.IsFalse(UndoInputGate.Allows(new UndoContext(true, true, true, true, false, false, false)));
            Assert.IsFalse(UndoInputGate.Allows(new UndoContext(true, true, true, false, true, false, false)));
            Assert.IsFalse(UndoInputGate.Allows(new UndoContext(true, true, true, false, false, true, false)));
            Assert.IsFalse(UndoInputGate.Allows(new UndoContext(true, true, true, false, false, false, true)));
        }

        [Test]
        public void ZFiresOneFrameLater() {
            var queue = new UndoPressQueue();
            Assert.IsFalse(queue.Step(true, false));
            Assert.IsTrue(queue.Step(false, false));
            Assert.IsFalse(queue.Step(false, false));
        }

        [Test]
        public void ZWithAbilityKeyInSameFrameIsDropped() {
            var queue = new UndoPressQueue();
            Assert.IsFalse(queue.Step(true, true));
            Assert.IsFalse(queue.Step(false, false));
        }

        [Test]
        public void PendingZIsDroppedWhenAbilityKeyComesOnTheFireFrame() {
            var queue = new UndoPressQueue();
            queue.Step(true, false);
            Assert.IsFalse(queue.Step(false, true));
            Assert.IsFalse(queue.Pending);
        }

        [Test]
        public void ResetClearsPending() {
            var queue = new UndoPressQueue();
            queue.Step(true, false);
            queue.Reset();
            Assert.IsFalse(queue.Step(false, false));
        }

        [Test]
        public void EveryDenialHasAMessage() {
            foreach (UndoDenial denial in System.Enum.GetValues(typeof(UndoDenial)))
                if (denial != UndoDenial.None)
                    Assert.IsNotEmpty(UndoMessages.For(denial), denial.ToString());
        }
    }
}

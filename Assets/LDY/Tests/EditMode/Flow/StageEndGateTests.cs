using LDY.Flow;
using LDY.Flow.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public class StageEndGateTests {
        [Test]
        public void TwoGoalsInOneFrameClearOnce() {
            var gate = new StageEndGate();
            Assert.IsTrue(gate.TryClaim(StageEnd.Cleared));
            Assert.IsFalse(gate.TryClaim(StageEnd.Cleared));
            Assert.AreEqual(StageEnd.Cleared, gate.Claimed);
        }

        [Test]
        public void GoalThenDeathKeepsClear() {
            var gate = new StageEndGate();
            Assert.IsTrue(gate.TryClaim(StageEnd.Cleared));
            Assert.IsFalse(gate.TryClaim(StageEnd.Restart));
            Assert.AreEqual(StageEnd.Cleared, gate.Claimed);
        }

        [Test]
        public void DeathThenGoalKeepsRestart() {
            var gate = new StageEndGate();
            Assert.IsTrue(gate.TryClaim(StageEnd.Restart));
            Assert.IsFalse(gate.TryClaim(StageEnd.Cleared));
        }

        [Test]
        public void ResetOpensNextAttempt() {
            var gate = new StageEndGate();
            gate.TryClaim(StageEnd.Restart);
            gate.Reset();
            Assert.IsTrue(gate.TryClaim(StageEnd.Cleared));
        }

        [Test]
        public void NoneIsNeverClaimed() {
            var gate = new StageEndGate();
            Assert.IsFalse(gate.TryClaim(StageEnd.None));
            Assert.AreEqual(StageEnd.None, gate.Claimed);
        }

        [TestCase(false, true, false, true)]
        [TestCase(true, true, false, false)]
        [TestCase(false, false, false, false)]
        [TestCase(false, true, true, false)]
        public void GoalContactRules(bool reached, bool primary, bool dying, bool expected) {
            Assert.AreEqual(expected, GoalContact.Accepts(reached, primary, dying));
        }

        private sealed class RecordingStore : IProgressStore {
            public int Saves;
            public bool SavedCleared;

            public ProgressModel Load() => new ProgressModel();

            public void Save(ProgressModel progress) {
                Saves++;
                SavedCleared = progress.IsCleared("1-1");
            }
        }

        [Test]
        public void RecordClearIsSavedBeforeReturning() {
            var store = new RecordingStore();
            var service = new ProgressService(store);
            service.RecordClear("1-1", 12.5);
            Assert.AreEqual(1, store.Saves);
            Assert.IsTrue(store.SavedCleared);
        }

        [Test]
        public void ClearReturnHasNoDelayByDefault() {
            var settings = UnityEngine.ScriptableObject.CreateInstance<FlowSettings>();
            Assert.AreEqual(0f, settings.clearReturnDelaySeconds);
            UnityEngine.Object.DestroyImmediate(settings);
        }
    }
}

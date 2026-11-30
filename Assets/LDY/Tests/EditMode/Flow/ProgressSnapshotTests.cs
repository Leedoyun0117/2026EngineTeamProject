using System;
using System.IO;
using LDY.Flow.Core;
using NUnit.Framework;

namespace LDY.Tests.Flow {
    public class ProgressSnapshotTests {
        private string _dir;
        private string _path;

        [SetUp]
        public void SetUp() {
            _dir = Path.Combine(Path.GetTempPath(), "ldy-flow-snapshot-" + Guid.NewGuid().ToString("N"));
            _path = Path.Combine(_dir, JsonProgressStore.FileName);
        }

        [TearDown]
        public void TearDown() {
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        private static ProgressModel Cleared(params string[] ids) {
            var model = new ProgressModel();
            foreach (var id in ids) model.RecordClear(id, 1d);
            return model;
        }

        [Test]
        public void UnlockThenRestoreReturnsOriginalProgress() {
            var store = new JsonProgressStore(_path);
            store.Save(Cleared("1-1"));
            var snapshot = new ProgressSnapshot(_path);

            Assert.IsTrue(snapshot.Take());
            var unlocked = store.Load();
            unlocked.ForceUnlock("3-6");
            unlocked.RecordClear("2-1", 2d);
            store.Save(unlocked);

            Assert.IsTrue(snapshot.Restore());
            var restored = store.Load();
            Assert.IsTrue(restored.IsCleared("1-1"));
            Assert.IsFalse(restored.IsCleared("2-1"));
            Assert.IsFalse(restored.IsForcedUnlocked("3-6"));
            Assert.IsFalse(snapshot.Exists);
        }

        [Test]
        public void SecondTakeKeepsFirstSnapshot() {
            var store = new JsonProgressStore(_path);
            store.Save(Cleared("1-1"));
            var snapshot = new ProgressSnapshot(_path);
            snapshot.Take();
            store.Save(Cleared("1-1", "1-2"));

            Assert.IsFalse(snapshot.Take());
            snapshot.Restore();
            Assert.IsFalse(store.Load().IsCleared("1-2"));
        }

        [Test]
        public void MissingProgressFileRestoresToEmpty() {
            var snapshot = new ProgressSnapshot(_path);
            snapshot.Take();
            new JsonProgressStore(_path).Save(Cleared("1-1"));

            snapshot.Restore();

            Assert.IsEmpty(new JsonProgressStore(_path).Load().Records);
        }

        [Test]
        public void RestoreWithoutSnapshotDoesNothing() {
            new JsonProgressStore(_path).Save(Cleared("1-1"));

            Assert.IsFalse(new ProgressSnapshot(_path).Restore());
            Assert.IsTrue(new JsonProgressStore(_path).Load().IsCleared("1-1"));
        }

        [Test]
        public void SummaryListsClearedAndForced() {
            var model = Cleared("1-2", "1-1");
            model.ForceUnlock("2-1");

            Assert.AreEqual("클리어 2개 [1-1, 1-2], 강제 해금 1개 [2-1]", ProgressSummary.Describe(model));
        }
    }
}

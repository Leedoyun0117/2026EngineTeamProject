using LDY.Pause.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public class PauseMenuModelTests {
        private static PauseMenuModel Opened(int volume = 7) {
            var model = new PauseMenuModel(volume);
            model.Open();
            return model;
        }

        [Test]
        public void StartsClosed() => Assert.IsFalse(new PauseMenuModel(5).IsOpen);

        [Test]
        public void ToggleOpensOnlyInStage() {
            var model = new PauseMenuModel(5);
            Assert.IsFalse(model.Toggle(false, false));
            Assert.IsFalse(model.IsOpen);
            Assert.IsTrue(model.Toggle(true, false));
            Assert.IsTrue(model.IsOpen);
        }

        [Test]
        public void ToggleIgnoredWhileLoading() {
            var model = new PauseMenuModel(5);
            Assert.IsFalse(model.Toggle(true, true));
            Assert.IsFalse(model.IsOpen);
            model.Open();
            Assert.IsFalse(model.Toggle(true, true));
            Assert.IsTrue(model.IsOpen);
        }

        [Test]
        public void ToggleClosesEvenAfterSessionEnded() {
            var model = Opened();
            Assert.IsTrue(model.Toggle(false, false));
            Assert.IsFalse(model.IsOpen);
        }

        [Test]
        public void OpenSelectsResume() {
            var model = Opened();
            model.Move(1);
            model.Close();
            model.Open();
            Assert.AreEqual(PauseItem.Resume, model.Selected);
        }

        [Test]
        public void MoveWrapsBothWays() {
            var model = Opened();
            model.Move(-1);
            Assert.AreEqual(PauseItem.Volume, model.Selected);
            model.Move(1);
            Assert.AreEqual(PauseItem.Resume, model.Selected);
            model.Move(1);
            Assert.AreEqual(PauseItem.Restart, model.Selected);
        }

        [Test]
        public void MoveIgnoredWhenClosed() {
            var model = new PauseMenuModel(5);
            model.Move(1);
            Assert.AreEqual(PauseItem.Resume, model.Selected);
        }

        [Test]
        public void ResumeClosesAndReports() {
            var model = Opened();
            Assert.AreEqual(PauseAction.Resume, model.Activate());
            Assert.IsFalse(model.IsOpen);
        }

        [Test]
        public void RestartAndSelectStayOpenUntilOutsideCloses() {
            var model = Opened();
            model.Move(1);
            Assert.AreEqual(PauseAction.Restart, model.Activate());
            Assert.IsTrue(model.IsOpen);
            model.Move(1);
            Assert.AreEqual(PauseAction.StageSelect, model.Activate());
            Assert.IsTrue(model.IsOpen);
        }

        [Test]
        public void ActivateOnVolumeDoesNothing() {
            var model = Opened();
            model.Move(-1);
            Assert.AreEqual(PauseAction.None, model.Activate());
            Assert.IsTrue(model.IsOpen);
        }

        [Test]
        public void ActivateWhenClosedDoesNothing() =>
            Assert.AreEqual(PauseAction.None, new PauseMenuModel(5).Activate());

        [Test]
        public void VolumeAdjustsOnlyOnVolumeItem() {
            var model = Opened(5);
            Assert.IsFalse(model.AdjustVolume(1));
            model.Move(-1);
            Assert.IsTrue(model.AdjustVolume(1));
            Assert.AreEqual(6, model.VolumeStep);
            Assert.IsTrue(model.AdjustVolume(-1));
            Assert.AreEqual(5, model.VolumeStep);
        }

        [Test]
        public void VolumeClampsAtEnds() {
            var model = Opened(PauseMenuModel.VolumeSteps);
            model.Move(-1);
            Assert.IsFalse(model.AdjustVolume(1));
            Assert.AreEqual(1f, model.Volume, 0.0001f);
            var low = Opened(0);
            low.Move(-1);
            Assert.IsFalse(low.AdjustVolume(-1));
            Assert.AreEqual(0f, low.Volume, 0.0001f);
        }

        [Test]
        public void VolumeStepRoundTrip() {
            Assert.AreEqual(7, PauseMenuModel.StepOf(0.7f));
            Assert.AreEqual(0, PauseMenuModel.StepOf(-3f));
            Assert.AreEqual(10, PauseMenuModel.StepOf(5f));
            Assert.AreEqual(0.3f, PauseMenuModel.VolumeOf(3), 0.0001f);
        }

        [Test]
        public void SetVolumeSnapsToStep() {
            var model = new PauseMenuModel(0);
            model.SetVolume(0.74f);
            Assert.AreEqual(7, model.VolumeStep);
            model.SetVolume(9f);
            Assert.AreEqual(PauseMenuModel.VolumeSteps, model.VolumeStep);
        }

        [TestCase(640, 360, 1)]
        [TestCase(1280, 720, 2)]
        [TestCase(1920, 1080, 3)]
        [TestCase(1920, 1000, 2)]
        [TestCase(500, 300, 1)]
        public void ScaleIsWholeNumber(int w, int h, int expected) =>
            Assert.AreEqual(expected, PauseScale.Factor(w, h));
    }
}

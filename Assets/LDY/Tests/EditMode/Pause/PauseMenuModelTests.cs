using LDY.Pause.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public class PauseMenuModelTests {
        [Test]
        public void StartsOnResume() => Assert.AreEqual(PauseItem.Resume, new PauseMenuModel().Selected);

        [Test]
        public void ItemOrderIsResumeSettingsKeyGuideRestartStageSelect() {
            var model = new PauseMenuModel();
            var order = new[] {
                PauseItem.Resume, PauseItem.Settings, PauseItem.KeyGuide, PauseItem.Restart, PauseItem.StageSelect
            };
            foreach (var item in order) {
                Assert.AreEqual(item, model.Selected);
                model.Move(1);
            }

            Assert.AreEqual(PauseItem.Resume, model.Selected);
        }

        [Test]
        public void MoveWrapsBothWays() {
            var model = new PauseMenuModel();
            model.Move(-1);
            Assert.AreEqual(PauseItem.StageSelect, model.Selected);
            model.Move(1);
            Assert.AreEqual(PauseItem.Resume, model.Selected);
        }

        [Test]
        public void ResetReturnsToResume() {
            var model = new PauseMenuModel();
            model.Move(2);
            model.Reset();
            Assert.AreEqual(PauseItem.Resume, model.Selected);
        }

        [TestCase(PauseItem.Resume, PauseAction.Resume)]
        [TestCase(PauseItem.Settings, PauseAction.OpenSettings)]
        [TestCase(PauseItem.KeyGuide, PauseAction.OpenKeyGuide)]
        [TestCase(PauseItem.Restart, PauseAction.Restart)]
        [TestCase(PauseItem.StageSelect, PauseAction.StageSelect)]
        public void ActivateReportsAction(PauseItem item, PauseAction expected) {
            var model = new PauseMenuModel();
            model.Select(item);
            Assert.AreEqual(expected, model.Activate());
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

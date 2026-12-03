using LDY.Flow.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public class SceneCatchUpTests {
        private const string Select = "Assets/LDY/Scenes/StageSelect.unity";
        private const string Title = "Assets/Scenes/LDY_TitleScene.unity";
        private const string Stage = "Assets/LDY/Scenes/Imported/Stage1-2_1-2.unity";

        [Test]
        public void RunsForDirectlyOpenedStageScene() =>
            Assert.IsTrue(SceneCatchUp.ShouldRun(false, false, false, false, Stage, Select, Title));

        [Test]
        public void SkipsWhenLoadEventAlreadyHandledIt() =>
            Assert.IsFalse(SceneCatchUp.ShouldRun(true, false, false, false, Stage, Select, Title));

        [Test]
        public void SkipsWhenSessionAlreadyActive() =>
            Assert.IsFalse(SceneCatchUp.ShouldRun(false, true, false, false, Stage, Select, Title));

        [Test]
        public void SkipsWhileLoadingOrPending() {
            Assert.IsFalse(SceneCatchUp.ShouldRun(false, false, true, false, Stage, Select, Title));
            Assert.IsFalse(SceneCatchUp.ShouldRun(false, false, false, true, Stage, Select, Title));
        }

        [Test]
        public void SkipsSelectAndTitleScenes() {
            Assert.IsFalse(SceneCatchUp.ShouldRun(false, false, false, false, Select, Select, Title));
            Assert.IsFalse(SceneCatchUp.ShouldRun(false, false, false, false, Title, Select, Title));
        }

        [Test]
        public void EmptyConfiguredPathsDoNotBlock() =>
            Assert.IsTrue(SceneCatchUp.ShouldRun(false, false, false, false, "", "", null));
    }
}

using LDY.Flow.Core;
using NUnit.Framework;

namespace LDY.Tests.Flow {
    public class StageLinkRuleTests {
        private const string Level = "Assets/JJB/JJBLevel.unity";
        private static readonly string[] Roots = { "LevelRoot", "Level1", "Stage1-1", "Stage1-2", "Stage1-5" };

        private static readonly string[] Imported = {
            "Assets/LDY/Scenes/Imported/Stage2-1_2-1.unity",
            "Assets/LDY/Scenes/Imported/Stage2-2_2-2.unity",
            "Assets/LDY/Scenes/Imported/Stage2-3_a.unity",
            "Assets/LDY/Scenes/Imported/Stage2-3_b.unity"
        };

        [TestCase(1, 0, "Stage1-Tutorial")]
        [TestCase(1, 3, "Stage1-3")]
        [TestCase(2, 6, "Stage2-6")]
        public void SubRootNameFollowsJibinNaming(int world, int number, string expected) {
            Assert.AreEqual(expected, StageLinkRule.SubRootName(world, number));
        }

        [Test]
        public void ExistingRootIsReady() {
            var link = StageLinkRule.ForSubRoot(Level, true, "Stage1-2", Roots);

            Assert.IsTrue(link.Ready);
            Assert.AreEqual(Level, link.ScenePath);
            Assert.AreEqual("Stage1-2", link.SubRootName);
        }

        [TestCase("Stage1-Tutorial")]
        [TestCase("Stage1-6")]
        public void MissingRootIsHidden(string root) {
            var link = StageLinkRule.ForSubRoot(Level, true, root, Roots);

            Assert.IsFalse(link.Ready);
            Assert.AreEqual("", link.ScenePath);
            Assert.AreEqual("", link.SubRootName);
        }

        [Test]
        public void MissingSceneIsHidden() {
            Assert.IsFalse(StageLinkRule.ForSubRoot(Level, false, "Stage1-1", null).Ready);
        }

        [Test]
        public void ImportedSceneIsMatchedById() {
            var link = StageLinkRule.ForImported("2-2", Imported);

            Assert.IsTrue(link.Ready);
            Assert.AreEqual(Imported[1], link.ScenePath);
            Assert.AreEqual("", link.SubRootName);
        }

        [Test]
        public void MissingImportedSceneIsHidden() {
            Assert.IsFalse(StageLinkRule.ForImported("2-T", Imported).Ready);
            Assert.IsFalse(StageLinkRule.ForImported("3-1", Imported).Ready);
        }

        [Test]
        public void IdDoesNotMatchLongerNumber() {
            var paths = new[] { "Assets/LDY/Scenes/Imported/Stage2-10_x.unity" };
            Assert.IsFalse(StageLinkRule.ForImported("2-1", paths).Ready);
        }

        [Test]
        public void AmbiguousImportedSceneIsHidden() {
            var link = StageLinkRule.ForImported("2-3", Imported);

            Assert.IsFalse(link.Ready);
            StringAssert.Contains("Stage2-3_a", link.Reason);
        }
    }
}

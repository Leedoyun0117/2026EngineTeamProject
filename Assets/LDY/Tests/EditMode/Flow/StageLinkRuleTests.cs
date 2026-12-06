using System.Linq;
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
        public void SceneNamedWithoutSuffixIsMatchedById() {
            var paths = new[] { "Assets/LDY/Scenes/Imported/Stage1-4.unity", "Assets/LDY/Scenes/Imported/Stage1-40.unity" };
            var link = StageLinkRule.ForImported("1-4", paths);

            Assert.IsTrue(link.Ready);
            Assert.AreEqual(paths[0], link.ScenePath);
        }

        // 스테이지 개편: 새 1-5 = 새 JSON에서 임포트한 Stage1-5_1-5 씬, 새 3-5 = 기존 3-6 씬.
        // 새 2-5 = Stage2-5_2-5 씬(팀원 커밋 a4dc883이 기존 2-6 내용을 옮기고 Stage2-6_2-6.unity를 지움).
        // 고아 씬(기존 1-5 Stage1-5.unity, 옛 3-5 Stage3-5_3-5.unity)은 어느 칸에도 연결하지 않는다.
        [TestCase("1-5", "Stage1-5_1-5.unity")]
        [TestCase("2-5", "Stage2-5_2-5.unity")]
        [TestCase("3-5", "Stage3-6_3-6.unity")]
        public void RenumberedStagePinsToItsOldScene(string id, string file) {
            var paths = new[] {
                "Assets/LDY/Scenes/Imported/Stage1-5.unity", "Assets/LDY/Scenes/Imported/Stage1-5_1-5.unity",
                "Assets/LDY/Scenes/Imported/Stage2-5_2-5.unity", "Assets/LDY/Scenes/Imported/Stage2-6_2-6.unity",
                "Assets/LDY/Scenes/Imported/Stage3-5_3-5.unity", "Assets/LDY/Scenes/Imported/Stage3-6_3-6.unity"
            };
            var link = StageLinkRule.ForImported(id, paths);

            Assert.IsTrue(link.Ready);
            StringAssert.EndsWith(file, link.ScenePath);
        }

        [TestCase("1-5", "Stage1-5.unity")]
        [TestCase("2-5", "Stage2-5.unity")]
        [TestCase("3-5", "Stage3-5_3-5.unity")]
        public void PinnedSceneMissingIsHiddenEvenIfSameIdSceneExists(string id, string orphan) {
            var link = StageLinkRule.ForImported(id, new[] { "Assets/LDY/Scenes/Imported/" + orphan });

            Assert.IsFalse(link.Ready);
        }

        [Test]
        public void OrphanScenesAreNotLinkedToAnyStageId() {
            // 0~2: 고아(기존 1-5, 옛 3-5)와 지워진 옛 2-6 파일 이름. 3~5: 칸에 연결되는 씬.
            var paths = new[] {
                "Assets/LDY/Scenes/Imported/Stage1-5.unity", "Assets/LDY/Scenes/Imported/Stage3-5_3-5.unity",
                "Assets/LDY/Scenes/Imported/Stage2-6_2-6.unity",
                "Assets/LDY/Scenes/Imported/Stage1-5_1-5.unity", "Assets/LDY/Scenes/Imported/Stage2-5_2-5.unity",
                "Assets/LDY/Scenes/Imported/Stage3-6_3-6.unity"
            };
            var linked = new[] { "1-5", "2-5", "3-5" }.Select(id => StageLinkRule.ForImported(id, paths).ScenePath).ToList();

            CollectionAssert.DoesNotContain(linked, paths[0]);
            CollectionAssert.DoesNotContain(linked, paths[1]);
            CollectionAssert.DoesNotContain(linked, paths[2]);
            CollectionAssert.AreEqual(new[] { paths[3], paths[4], paths[5] }, linked);
        }

        // 파일 이름만 보고 id·월드를 추정하는 도구가 개편된 씬을 바로 알아보게 하는 보조 규칙.
        [TestCase("Stage1-5_1-5.unity", "1-5", 1)]
        [TestCase("Stage2-5_2-5.unity", "2-5", 2)]
        [TestCase("Stage3-6_3-6.unity", "3-5", 3)]
        public void PinnedFileNameResolvesToFlowIdAndWorld(string file, string id, int world) {
            Assert.IsTrue(StageLinkRule.TryPinnedId(file, out var found));
            Assert.AreEqual(id, found);
            Assert.IsTrue(StageLinkRule.TryWorldOfId(found, out var w));
            Assert.AreEqual(world, w);
            Assert.IsFalse(StageLinkRule.IsOrphan(file));
        }

        [TestCase("Stage1-5.unity")]
        [TestCase("Stage3-5_3-5.unity")]
        public void OrphanFileNamesAreRecognized(string file) {
            Assert.IsTrue(StageLinkRule.IsOrphan(file));
            Assert.IsFalse(StageLinkRule.TryPinnedId(file, out _));
        }

        [TestCase("Stage1-4.unity")]
        [TestCase("Stage2-2_2-2.unity")]
        [TestCase("Stage3-4_3-4.unity")]
        public void OrdinaryFileNamesAreNeitherPinnedNorOrphan(string file) {
            Assert.IsFalse(StageLinkRule.TryPinnedId(file, out _));
            Assert.IsFalse(StageLinkRule.IsOrphan(file));
        }

        [TestCase("", false)]
        [TestCase("x", false)]
        [TestCase("-5", false)]
        public void WorldOfBadIdIsRejected(string id, bool ok) {
            Assert.AreEqual(ok, StageLinkRule.TryWorldOfId(id, out _));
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

        // ---- StageLinkAudit: 시연 흐름이 끊기는 원인 판정 ----

        [Test]
        public void SceneInBuildPassesAndMissingSceneIsReported() {
            var build = new[] { Level, Imported[0] };
            var shown = new[] { ("1-1", Level), ("2-1", Imported[0]), ("2-2", Imported[1]), ("2-4", "") };

            var problems = StageLinkAudit.MissingFromBuild(shown, build);

            Assert.AreEqual(2, problems.Count);
            StringAssert.StartsWith("2-2:", problems[0]);
            StringAssert.StartsWith("2-4:", problems[1]);
        }

        [Test]
        public void ShownNotReadySlotBreaksChain() {
            var slots = new[] {
                new StageSlot("1-1", 1, 1, true),
                new StageSlot("1-2", 1, 2, false),
                new StageSlot("1-3", 1, 3, true)
            };

            var problems = StageLinkAudit.ChainBreaks(slots);

            Assert.AreEqual(1, problems.Count);
            StringAssert.StartsWith("1-2:", problems[0]);
        }

        [Test]
        public void HiddenSlotsAndLastNotReadyDoNotBreakChain() {
            var slots = new[] {
                new StageSlot("1-T", 1, 0, false, true),
                new StageSlot("1-1", 1, 1, true),
                new StageSlot("1-6", 1, 6, false, true),
                new StageSlot("2-1", 2, 1, true),
                new StageSlot("2-2", 2, 2, false)
            };

            CollectionAssert.IsEmpty(StageLinkAudit.ChainBreaks(slots));
        }

        [Test]
        public void MissingGoalStartOrRootIsReported() {
            var facts = new[] {
                new StageSceneFacts("1-1", true, 1, true),
                new StageSceneFacts("1-2", true, 0, true),
                new StageSceneFacts("1-3", true, 1, false),
                new StageSceneFacts("1-4", false, 0, false)
            };

            var problems = StageLinkAudit.MissingMarkers(facts);

            Assert.AreEqual(3, problems.Count);
            StringAssert.Contains("1-2: Goal", problems[0]);
            StringAssert.Contains("1-3: Start", problems[1]);
            StringAssert.Contains("1-4:", problems[2]);
        }
    }
}

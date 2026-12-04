using LDY.Flow.Core;
using NUnit.Framework;
using static LDY.Tests.Flow.FlowTestSlots;

namespace LDY.Tests.Flow {
    // 1월드 연결을 JJBLevel 하위 루트에서 Imported 씬으로 바꿔도 진행도 id(1-1~1-5)는 그대로여야 기존 기록이 읽힌다.
    public class ProgressIdCompatTests {
        // 2026-11-29에 하위 루트 방식으로 저장된 실제 progress.json.
        private const string SavedBeforeSwitch = "{\n  \"version\": 1,\n  \"stages\": [\n" +
            "    {\"id\": \"1-1\", \"cleared\": true, \"best\": 21.171600341796875},\n" +
            "    {\"id\": \"1-2\", \"cleared\": true, \"best\": 16.39715576171875},\n" +
            "    {\"id\": \"1-3\", \"cleared\": true, \"best\": 19.175445556640625},\n" +
            "    {\"id\": \"1-4\", \"cleared\": true, \"best\": 57.543365478515625},\n" +
            "    {\"id\": \"1-5\", \"cleared\": true, \"best\": 6.44464111328125},\n" +
            "    {\"id\": \"1-T\", \"cleared\": true, \"best\": 20.875606536865234}\n  ],\n  \"unlocked\": []\n}\n";

        private static readonly string[] ImportedScenes = {
            "Assets/LDY/Scenes/Imported/Stage1-1_1-1.unity",
            "Assets/LDY/Scenes/Imported/Stage1-2_1-2.unity",
            "Assets/LDY/Scenes/Imported/Stage1-3_1-3.unity",
            "Assets/LDY/Scenes/Imported/Stage1-4_1-4.unity",
            "Assets/LDY/Scenes/Imported/Stage1-5.unity", // 기존 1-5(고아). 연결 안 됨
            "Assets/LDY/Scenes/Imported/Stage3-5_3-5.unity", // 옛 3-5(고아). 연결 안 됨
            "Assets/LDY/Scenes/Imported/Stage1-5_1-5.unity", // 새 1-5
            "Assets/LDY/Scenes/Imported/Stage2-1_2-1.unity"
        };

        // 바꾼 뒤 카탈로그 모양: 1-T·2-T·3-T 숨김, 나머지 Ready.
        private static StageSlot[] AfterSwitch() => WithHidden(FromPlan(_ => true), "1-T", "2-T", "3-T");

        [TestCase(1, "Assets/LDY/Scenes/Imported/Stage1-1_1-1.unity")]
        [TestCase(5, "Assets/LDY/Scenes/Imported/Stage1-5_1-5.unity")] // 새 1-5 = 새 JSON에서 임포트한 씬
        public void PlanIdFindsImportedSceneAsWholeScene(int number, string expected) {
            var link = StageLinkRule.ForImported(StageNaming.Id(1, number), ImportedScenes);

            Assert.IsTrue(link.Ready);
            Assert.AreEqual(expected, link.ScenePath);
            Assert.AreEqual("", link.SubRootName);
        }

        [TestCase("1-T")]
        [TestCase("1-6")] // 개편으로 사라진 id
        public void StageOneWithoutImportedSceneStaysHidden(string id) {
            Assert.IsFalse(StageLinkRule.ForImported(id, ImportedScenes).Ready);
        }

        [Test]
        public void SavedProgressReadsAsClearedWithSameIds() {
            var slots = AfterSwitch();
            var progress = ProgressJson.Read(SavedBeforeSwitch);

            foreach (var number in new[] { 1, 2, 3, 4, 5 }) {
                var id = StageNaming.Id(1, number);
                Assert.AreEqual(StageStatus.Cleared, UnlockPolicy.StatusOf(slots, IndexOf(slots, id), progress), id);
            }

            Assert.AreEqual(StageStatus.Open, UnlockPolicy.StatusOf(slots, IndexOf(slots, "2-1"), progress));
            Assert.IsTrue(progress.TryGetBest("1-4", out var best));
            Assert.AreEqual(57.543365478515625d, best);
        }

        [Test]
        public void SavedProgressSurvivesRewrite() {
            var reread = ProgressJson.Read(ProgressJson.Write(ProgressJson.Read(SavedBeforeSwitch)));

            Assert.IsTrue(reread.IsCleared("1-1"));
            Assert.IsTrue(reread.IsCleared("1-5"));
            Assert.IsTrue(reread.IsCleared("1-T"));
        }
    }
}

using System.Collections.Generic;
using System.IO;
using System.Linq;
using LDY.StageImport.Core;
using NUnit.Framework;
using UnityEngine;
using FlowPlan = LDY.Flow.Core.StagePlan;

namespace LDY.Tests {
    // 레벨 툴 12-04 내보내기(Data/stages_1204.json)로 새 1-5만 임포트하기 위한 확인. 옛 stages1.json은 안 읽음
    // 프로젝트 안 실제 JSON. 파일 없으면 Inconclusive
    public sealed class NewStageJson1204Tests {
        private const string JsonRelative = "LDY/Data/stages_1204.json";
        private const string NewFirstStageMapId = "vkyyseck";

        private static CursorStageFile Load() {
            var path = Path.Combine(Application.dataPath, JsonRelative);
            if (!File.Exists(path)) Assert.Inconclusive(path + " 없음");
            return CursorStageParser.Parse(File.ReadAllText(path));
        }

        private static ToolStage FindStage(CursorStageFile file, string name) =>
            file.Stages.Single(s => s.Name == name);

        [Test]
        public void EveryNameBecomesItsOwnStageId_NoConflicts() {
            var result = StageIdAssigner.Assign(Load(), new SlotIdRule(true, "T"));

            Assert.IsEmpty(result.IdConflicts);
            Assert.IsEmpty(result.WorldMismatches);
            Assert.IsEmpty(result.MissingInStages);
            Assert.IsEmpty(result.Duplicates);
            Assert.IsEmpty(result.Unslotted);
            Assert.AreEqual(15, result.Assigned.Count);
            CollectionAssert.AllItemsAreUnique(result.Assigned.Select(a => a.StageId));
        }

        [Test]
        public void NewFirstWorldFifthMapIsStage1_5() {
            var result = StageIdAssigner.Assign(Load(), new SlotIdRule(true, "T"));
            var one = result.Assigned.Single(a => a.MapId == NewFirstStageMapId);

            Assert.AreEqual("1-5", one.StageId);
            Assert.AreEqual(1, one.World);
            Assert.AreEqual(IdSource.Name, one.Source);
        }

        [Test]
        public void WorldsHaveFiveSlotsEach_NoSixth() {
            var slots = Load().Slots;

            Assert.AreEqual(3, slots.Count);
            foreach (var slot in slots) Assert.AreEqual(5, slot.Ids.Count);
            CollectionAssert.DoesNotContain(Load().Stages.Select(s => s.Name), "2-6");
            CollectionAssert.DoesNotContain(Load().Stages.Select(s => s.Name), "3-6");
        }

        [Test]
        public void Stage1_5_Is48x20() {
            var stage = FindStage(Load(), "1-5");

            Assert.AreEqual(48, stage.Width);
            Assert.AreEqual(20, stage.Height);
            Assert.AreEqual(48 * 20, stage.Cells.Count);
        }

        // 기획 표(StagePlan) 1-5 능력 = 새 1-5 흡수 픽업
        [Test]
        public void Stage1_5_PickupsMatchStagePlanAbilities() {
            var stage = FindStage(Load(), "1-5");
            var inMap = stage.Cells.Select(c => ToolKeys.AbilityOf(c ?? "")).Where(a => a != null).OrderBy(a => a).ToList();
            var plan = FlowPlan.Entries.Single(e => e.World == 1 && e.Number == 5).Abilities.OrderBy(a => a).ToList();

            CollectionAssert.AreEqual(plan, inMap);
            CollectionAssert.AreEquivalent(new[] { "pause", "alpha", "drag", "cut" }, inMap);
        }

        // 새 1-5 신호 묶음: 드래그 UI 앞 세 칸·자르기 UI 앞 세 칸 모두 "신호가 가면 사라지는 블록"(기획자 확인, 툴 데이터 수정 완료)
        // 나타남 영역은 없음. 스위치 → 드래그 쪽, 버튼 → 자르기 쪽은 위치로 고정(SignalFixedLinks)
        // JSON(툴 칸, y=0이 위) 칸을 씬 칸(x, 높이-1-y)으로 바꿔 고정 표와 대조
        [Test]
        public void Stage1_5_BothUiGroupsAreDisappearBlocks_AndPairedByPosition() {
            var file = Load();
            var stage = FindStage(file, "1-5");
            var keys = StageGrids.Keys(stage);

            Assert.IsEmpty(CellsNamed(file, stage, keys, "신호가 가면 나타남"), "나타남 칸이 남아 있지 않다");
            Assert.IsEmpty(CellsNamed(file, stage, keys, "신호가 가면 나타나는 블록"));
            var disappear = CellsNamed(file, stage, keys, "신호가 가면 사라지는 블록");
            var button = CellsNamed(file, stage, keys, "버튼");
            var sw = CellsNamed(file, stage, keys, "스위치");

            // 기대값은 툴 칸(위→아래 y)으로 적고 ToolToSceneY로 변환해 비교. CellsNamed 반환값은 씬 칸
            // 툴 칸: 스위치 (28,15), 버튼 (3,9), 드래그 UI 앞 (0,8)(1,8)(1,9), 자르기 UI 앞 (17,8)(18,8)(17,9)
            var h = stage.Height;
            (int x, int y) ToScene((int x, int y) tool) => (tool.x, ToolToSceneY(tool.y, h));
            CollectionAssert.AreEquivalent(new[] { ToScene((28, 15)) }, sw);
            CollectionAssert.AreEquivalent(new[] { ToScene((3, 9)) }, button);
            CollectionAssert.AreEquivalent(new[] {
                ToScene((0, 8)), ToScene((1, 8)), ToScene((1, 9)), ToScene((17, 8)), ToScene((18, 8)), ToScene((17, 9))
            }, disappear);

            var drag = disappear.Where(c => c.x <= 1).ToList();
            var cut = disappear.Where(c => c.x >= 17).ToList();
            Assert.AreEqual(3, drag.Count);
            Assert.AreEqual(3, cut.Count);

            // 이미 씬 칸이라 그대로 사각형으로
            List<GridRect> ToRects(List<(int x, int y)> cells) => cells.Select(c => new GridRect(c.x, c.y, 1, 1)).ToList();
            var dragRects = ToRects(drag);
            var cutRects = ToRects(cut);
            var sources = new List<SignalSource> {
                new SignalSource(0, SignalSourceKind.NormalButton, "버튼", button[0].x + 0.5f, button[0].y + 0.5f, null),
                new SignalSource(1, SignalSourceKind.Switch, "스위치", sw[0].x + 0.5f, sw[0].y + 0.5f, null)
            };

            Assert.IsTrue(SignalFixedLinks.TryPin("1-5", dragRects, out var dragPin));
            Assert.IsTrue(SignalFixedLinks.TryPin("1-5", cutRects, out var cutPin));
            var plans = SignalLinkRules.Assign(new[] {
                new SignalRequest("Drag", AreaFillKind.DisappearDoor, dragRects, false, dragPin),
                new SignalRequest("Cut", AreaFillKind.DisappearDoor, cutRects, false, cutPin)
            }, sources, new Dictionary<int, string>());
            Assert.AreEqual("스위치", plans.First(p => p.Request.Group == "Drag").Source.Name);
            Assert.AreEqual("버튼", plans.First(p => p.Request.Group == "Cut").Source.Name);
            Assert.IsTrue(plans.All(p => p.Status == SignalLinkStatus.Link));
        }

        // 죽는 블록(c_qmur0ylt)은 가시(spike) 타일로 배치: 대응표가 Spike 타일 대체면 Hazard 가시와 같은 키·배치
        [Test]
        public void DeathBlockResolvesToSpikeTile() {
            var file = Load();
            var custom = file.FindCustom("c_qmur0ylt");
            Assert.IsNotNull(custom);
            Assert.AreEqual("죽는 블록", custom.Name);

            var index = new CustomNameIndex();
            index.Add(new CustomRule("죽는 블록", CustomBinding.Group4, CustomSizing.Stretch, false, CustomTileReplace.Spike), null);
            var result = CustomBlockResolver.Resolve(custom, index, NoExtraRules.Instance);

            Assert.AreEqual(CustomOutcome.CustomTile, result.Outcome);
            Assert.AreEqual(ToolKeys.Spike, result.Key);
            Assert.AreEqual(Placement.Tile, result.Rule.Placement);
        }

        // 새 1-5엔 레버 칸 없음 → 레버 연결 준비 불필요
        [Test]
        public void Stage1_5_HasNoLever() {
            var file = Load();
            var stage = FindStage(file, "1-5");
            var keys = StageGrids.Keys(stage);

            Assert.IsEmpty(CellsNamed(file, stage, keys, "레버"));
        }

        // 툴 칸(위에서 아래로 센 y) → 씬 칸(아래에서 위로 센 y): sceneY = h-1-toolY (h=20). 월드 중심은 씬 칸 + 0.5.
        private static int ToolToSceneY(int toolY, int height) => height - 1 - toolY;

        private static List<(int x, int y)> CellsNamed(CursorStageFile file, ToolStage stage, StageGrid<string> keys, string name) {
            var found = new List<(int x, int y)>();
            var wanted = CustomNames.Normalize(name);
            for (var y = 0; y < stage.Height; y++)
            for (var x = 0; x < stage.Width; x++) {
                var key = keys[x, y];
                if (string.IsNullOrEmpty(key) || !key.StartsWith(ToolKeys.CustomPrefix)) continue;
                var custom = file.FindCustom(key);
                if (custom != null && CustomNames.Normalize(custom.Name) == wanted) found.Add((x, y));
            }

            return found;
        }
    }
}

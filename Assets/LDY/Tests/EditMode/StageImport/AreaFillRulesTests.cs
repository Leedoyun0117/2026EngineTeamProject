using System.Collections.Generic;
using System.Linq;
using LDY.StageImport.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public sealed class AreaFillRulesTests {
        private static GridPoint P(int x, int y) => new GridPoint(x, y);
        private static GridRect R(int x, int y, int w, int h) => new GridRect(x, y, w, h);

        // ---- 영역 이름 → 채울 것 ----

        [TestCase("신호가 가면 나타남_Area_0", AreaFillKind.AppearDoor)]
        [TestCase("신호가 가면 나타남_Area_12", AreaFillKind.AppearDoor)]
        [TestCase("신호가가면나타남", AreaFillKind.AppearDoor)]               // 띄어쓰기 차이
        [TestCase("신호가 가면  나타남 ", AreaFillKind.AppearDoor)]
        [TestCase("신호가 가면 사라짐_Area_0", AreaFillKind.DisappearDoor)]
        [TestCase("신호가 가면 사라지는 블록", AreaFillKind.DisappearDoor)]
        [TestCase("올라가면 보이는 영역_Area_1", AreaFillKind.Blind)]
        [TestCase("올라가면보이는영역", AreaFillKind.Blind)]
        [TestCase("버튼문 테스트 열림_Area_0", AreaFillKind.ButtonDoor)]
        [TestCase("DarkArea_0", AreaFillKind.None)]
        [TestCase("TabArea_0", AreaFillKind.None)]
        [TestCase("", AreaFillKind.None)]
        [TestCase(null, AreaFillKind.None)]
        public void Name_MapsToKind(string name, AreaFillKind kind) {
            Assert.AreEqual(kind, AreaFillRules.KindFor(name));
        }

        [TestCase("올라가면 보이는 영역_Area_0", "올라가면 보이는 영역")]
        [TestCase("신호가 가면 나타남_Area_10", "신호가 가면 나타남")]
        [TestCase("이름_Area_", "이름_Area_")]          // 번호 없음 → 그대로
        [TestCase("이름_Area_x", "이름_Area_x")]
        [TestCase("_Area_0", "_Area_0")]                // 이름 없음 → 그대로
        [TestCase("DarkArea_0", "DarkArea_0")]
        public void AreaName_StripsNumberedSuffixOnly(string objectName, string expected) {
            Assert.AreEqual(expected, AreaFillRules.AreaNameOf(objectName));
        }

        [Test]
        public void Kind_MapsToHesPrefab() {
            Assert.AreEqual("Assets/HES/prefab/SwitchToVisibleDoor.prefab", AreaFillRules.PrefabPathFor(AreaFillKind.AppearDoor));
            Assert.AreEqual("Assets/HES/prefab/SwitchToInvisibleDoor.prefab", AreaFillRules.PrefabPathFor(AreaFillKind.DisappearDoor));
            Assert.AreEqual("Assets/HES/prefab/Blind.prefab", AreaFillRules.PrefabPathFor(AreaFillKind.Blind));
            Assert.IsNull(AreaFillRules.PrefabPathFor(AreaFillKind.None));
            Assert.IsTrue(AreaFillRules.UsesSignalGroup(AreaFillKind.AppearDoor));
            Assert.IsTrue(AreaFillRules.UsesSignalGroup(AreaFillKind.DisappearDoor));
            Assert.IsFalse(AreaFillRules.UsesSignalGroup(AreaFillKind.Blind));
            Assert.IsTrue(AreaFillRules.UsesSignalGroup(AreaFillKind.ButtonDoor));
            Assert.AreEqual("Assets/HES/prefab/StandardDoor.prefab", AreaFillRules.PrefabPathFor(AreaFillKind.ButtonDoor));
            Assert.IsFalse(AreaFillRules.StartsActive(AreaFillKind.AppearDoor));
            Assert.IsTrue(AreaFillRules.StartsActive(AreaFillKind.DisappearDoor));
            Assert.IsTrue(AreaFillRules.StartsActive(AreaFillKind.ButtonDoor));
            Assert.AreEqual("SignalGroup_신호가 가면 나타남_Area_0", AreaFillRules.GroupName("신호가 가면 나타남_Area_0"));
        }

        // ---- 칸 범위 → 자리·개수 ----

        [Test]
        public void Door_OnePerCell_BottomRowFirst() {
            // 3-5 "신호가 가면 나타남_Area_0": x[1,2] y[10,11] + x[0,2] y[11,12] → 3칸
            var cells = AreaFillRules.CellsOf(new[] { R(1, 10, 1, 1), R(0, 11, 2, 1) });
            var pieces = AreaFillRules.Pieces(AreaFillKind.AppearDoor, cells);
            CollectionAssert.AreEqual(new[] { R(1, 10, 1, 1), R(0, 11, 1, 1), R(1, 11, 1, 1) }, pieces);
            Assert.AreEqual(1.5f, pieces[0].CenterX, 1e-5f);
            Assert.AreEqual(10.5f, pieces[0].CenterY, 1e-5f);
        }

        [Test]
        public void Door_RowOfNine_NineCells() {
            // 2-6 "신호가 가면 나타남_Area_1": x[11,20] y[11,12]
            var pieces = AreaFillRules.Pieces(AreaFillKind.AppearDoor, AreaFillRules.CellsOf(new[] { R(11, 11, 9, 1) }));
            Assert.AreEqual(9, pieces.Count);
            Assert.IsTrue(pieces.All(p => p.Width == 1 && p.Height == 1 && p.Y == 11));
            CollectionAssert.AreEqual(Enumerable.Range(11, 9).ToArray(), pieces.Select(p => p.X).ToArray());
        }

        [Test]
        public void Blind_OnePerCoverRect_NotBoundingBox() {
            // 2-3 "올라가면 보이는 영역_Area_1": 가로 x[3,10] y[6,7] + 세로 x[9,10] y[7,20] → L자 20칸, 사각형 2개
            var cells = AreaFillRules.CellsOf(new[] { R(3, 6, 7, 1), R(9, 7, 1, 13) });
            Assert.AreEqual(20, cells.Count);
            var pieces = AreaFillRules.Pieces(AreaFillKind.Blind, cells);
            Assert.AreEqual(2, pieces.Count);
            Assert.AreEqual(20, pieces.Sum(p => p.Width * p.Height));     // 영역 밖 칸을 가리지 않는다
            CollectionAssert.AreEquivalent(cells, AreaFillRules.CellsOf(pieces));
        }

        [Test]
        public void Blind_SingleRow_OneStretched() {
            // 2-3 "올라가면 보이는 영역_Area_0": x[0,3] y[5,6]
            var pieces = AreaFillRules.Pieces(AreaFillKind.Blind, AreaFillRules.CellsOf(new[] { R(0, 5, 3, 1) }));
            CollectionAssert.AreEqual(new[] { R(0, 5, 3, 1) }, pieces);
            Assert.AreEqual(1.5f, pieces[0].CenterX, 1e-5f);
            Assert.AreEqual(5.5f, pieces[0].CenterY, 1e-5f);
        }

        [Test]
        public void OverlappingRects_CountCellsOnce() {
            var cells = AreaFillRules.CellsOf(new[] { R(0, 0, 2, 1), R(1, 0, 2, 1) });
            Assert.AreEqual(3, cells.Count);
            Assert.AreEqual(3, AreaFillRules.Pieces(AreaFillKind.DisappearDoor, cells).Count);
        }

        [Test]
        public void None_PlacesNothing() {
            Assert.AreEqual(0, AreaFillRules.Pieces(AreaFillKind.None, new[] { P(0, 0) }).Count);
            Assert.AreEqual(0, AreaFillRules.Pieces(AreaFillKind.Blind, new GridPoint[0]).Count);
        }

        // ---- 다시 실행 ----

        [Test]
        public void PieceName_IsStablePerSpot() {
            Assert.AreEqual("AreaFill_AppearDoor_27_8_1x1", AreaFillRules.PieceName(AreaFillKind.AppearDoor, R(27, 8, 1, 1)));
            Assert.AreEqual("AreaFill_Blind_3_6_7x1", AreaFillRules.PieceName(AreaFillKind.Blind, R(3, 6, 7, 1)));
            Assert.IsTrue(AreaFillRules.IsPieceName("AreaFill_Blind_3_6_7x1"));
            Assert.IsFalse(AreaFillRules.IsPieceName("Label"));
        }

        [Test]
        public void Rerun_KeepsCount() {
            var pieces = AreaFillRules.Pieces(AreaFillKind.AppearDoor, AreaFillRules.CellsOf(new[] { R(26, 10, 2, 1) }));
            var planned = pieces.Select(p => AreaFillRules.PieceName(AreaFillKind.AppearDoor, p)).ToList();

            // 첫 실행: 자식은 이름표뿐 → 2개 놓음
            var first = AreaFillRules.Diff(new[] { "Label" }, planned);
            Assert.AreEqual(2, first.Create.Count);
            Assert.AreEqual(0, first.Keep.Count + first.Remove.Count);

            // 두 번째: 놓은 것 그대로 → 새로 0, 지움 0
            var children = new List<string> { "Label" };
            children.AddRange(first.Create);
            var second = AreaFillRules.Diff(children, planned);
            Assert.AreEqual(0, second.Create.Count);
            Assert.AreEqual(2, second.Keep.Count);
            Assert.AreEqual(0, second.Remove.Count);
            Assert.AreEqual(planned.Count, second.Keep.Count + second.Create.Count);
        }

        [Test]
        public void Rerun_RemovesDuplicateAndStale_IgnoresOtherChildren() {
            var planned = new[] { "AreaFill_AppearDoor_0_0_1x1" };
            var diff = AreaFillRules.Diff(new[] {
                "AreaFill_AppearDoor_0_0_1x1", "AreaFill_AppearDoor_0_0_1x1",   // 손으로 복제한 것
                "AreaFill_AppearDoor_5_5_1x1",                                  // 영역이 바뀌어 계획에 없는 자리
                "Label", "Something"
            }, planned);
            CollectionAssert.AreEqual(planned, diff.Keep.ToArray());
            Assert.AreEqual(0, diff.Create.Count);
            CollectionAssert.AreEqual(new[] { "AreaFill_AppearDoor_0_0_1x1", "AreaFill_AppearDoor_5_5_1x1" }, diff.Remove.ToArray());
        }

        // ---- 월드 그림: 나타나는 블록은 신호 블록과 같은 그림, 바탕은 SwitchToVisibleDoor ----

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void AppearBlock_HasWorldCell_SameArtAsSignalBlock_ExceptDarkWorld2(int world) {
            Assert.IsTrue(WorldObjectMap.TryGet(WorldObjectKind.AppearBlock, world, out var appear));
            Assert.IsTrue(WorldObjectMap.TryGet(WorldObjectKind.SignalBlock, world, out var signal));
            Assert.AreEqual(AreaFillRules.AppearDoorPrefab, appear.BasePath);
            if (world == 2) StringAssert.EndsWith("stage2_explorer_objects/tree_row_block_dark.aseprite", appear.Parts[0].ArtPath);
            else Assert.AreEqual(signal.Parts[0].ArtPath, appear.Parts[0].ArtPath);
            Assert.AreEqual("on", appear.Parts[0].StillTag);
            Assert.AreEqual(WorldObjectPaths.Variant("AppearBlock", world), appear.VariantPath);
        }

        [Test]
        public void AppearDoor_ResolvesToVariantWhenReady_ElseHes() {
            const string area = "신호가 가면 나타남";
            Assert.AreEqual(WorldObjectPaths.Variant("AppearBlock", 2),
                WorldObjectRules.PrefabFor(area, AreaFillRules.AppearDoorPrefab, 2, _ => true, out _));
            Assert.AreEqual(AreaFillRules.AppearDoorPrefab,
                WorldObjectRules.PrefabFor(area, AreaFillRules.AppearDoorPrefab, 2, _ => false, out _));
            // 사라짐 영역은 기존 신호 블록 Variant
            Assert.AreEqual(WorldObjectPaths.Variant("SignalBlock", 3),
                WorldObjectRules.PrefabFor("신호가 가면 사라짐", AreaFillRules.DisappearDoorPrefab, 3, _ => true, out _));
        }
    }
}

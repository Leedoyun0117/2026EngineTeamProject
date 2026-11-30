using LDY.StageImport.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public sealed class WorldBoxMapTests {
        [TestCase("1-1", 1, "Assets/LDY/Prefab/Objects/BoxStage1_LDY.prefab")]
        [TestCase("2-3", 2, "Assets/LDY/Prefab/Objects/BoxStage2_LDY.prefab")]
        [TestCase("3-5", 3, "Assets/LDY/Prefab/Objects/BoxStage3_LDY.prefab")]
        public void KnownWorld_MapsToItsBox(string mapId, int world, string path) {
            Assert.AreEqual(path, WorldBoxMap.PathForMapId(mapId, out var w, out var fellBack));
            Assert.AreEqual(world, w);
            Assert.IsFalse(fellBack);
        }

        [Test]
        public void UnknownWorld_FallsBackToStage2Box_AndFlagsWarning() {
            Assert.AreEqual("Assets/LDY/Prefab/Objects/BoxStage2_LDY.prefab", WorldBoxMap.PathFor(9, out var fellBack));
            Assert.IsTrue(fellBack);
        }

        [Test]
        public void UnparsableId_FallsBackToStage2Box_AndFlagsWarning() {
            Assert.AreEqual("Assets/LDY/Prefab/Objects/BoxStage2_LDY.prefab",
                WorldBoxMap.PathForMapId("Tutorial", out var w, out var fellBack));
            Assert.AreEqual(WorldBoxMap.FallbackWorld, w);
            Assert.IsTrue(fellBack);
        }

        [Test]
        public void Bases_KeepCurrentWorldOriginal() {
            Assert.AreEqual(WorldBoxMap.MainBox, WorldBoxMap.SpecFor(1, out _).BasePath);
            Assert.AreEqual(WorldBoxMap.MainBoxStage2, WorldBoxMap.SpecFor(2, out _).BasePath);
            Assert.AreEqual(WorldBoxMap.MainBox, WorldBoxMap.SpecFor(3, out _).BasePath);
        }

        [TestCase(1, "box_cd_case", "stage1_music_objects/box_cd_case.aseprite")]
        [TestCase(2, "document_box", "stage2_explorer_objects/document_box.aseprite")]
        [TestCase(3, "trash_box", "stage3_recycle_objects/trash_box.aseprite")]
        public void World_UsesItsOwnArt(int world, string spriteName, string artSuffix) {
            var spec = WorldBoxMap.SpecFor(world, out _);
            Assert.AreEqual(spriteName, spec.SpriteName);
            StringAssert.EndsWith(artSuffix, spec.ArtPath);
        }

        [Test]
        public void World3_NoLongerBorrowsDocumentBox() {
            Assert.AreEqual(WorldBoxMap.TrashArt, WorldBoxMap.SpecFor(3, out _).ArtPath);
            Assert.AreNotEqual(WorldBoxMap.DocumentArt, WorldBoxMap.SpecFor(3, out _).ArtPath);
        }

        [Test]
        public void AllWorlds_UseOneCellCollider() {
            int count = 0;
            foreach (var spec in WorldBoxMap.All) {
                Assert.AreEqual(1f, spec.ColliderSize, $"월드 {spec.World}");
                count++;
            }

            Assert.AreEqual(3, count);
        }

        [Test]
        public void Placeholder_IsSeedDefaultsOnly() {
            Assert.IsTrue(WorldBoxMap.IsPlaceholder(null));
            Assert.IsTrue(WorldBoxMap.IsPlaceholder(WorldBoxMap.MainBox));
            Assert.IsTrue(WorldBoxMap.IsPlaceholder(WorldBoxMap.MainBoxStage2));
            Assert.IsTrue(WorldBoxMap.IsPlaceholder("Assets/LDY/Prefabs/Stage1/Stage1_BoxCdCase.prefab"));
            Assert.IsFalse(WorldBoxMap.IsPlaceholder("Assets/LDY/Prefab/Objects/BoxStage2_LDY.prefab"));
            Assert.IsFalse(WorldBoxMap.IsPlaceholder("Assets/KBG/MyBox.prefab"));   // 직접 지정 → 덮어쓰지 않음
        }

        // ---- 칸 중심 배치 (임포터 PrefabAligner.Center와 같은 계산) ----

        [TestCase(49, 15)]
        [TestCase(0, 0)]
        [TestCase(-3, -1)]   // JJBLevel처럼 음수 좌표
        public void Importer_CellCenter_IsHalfCell(int x, int y) {
            var cell = GridRect.Cell(new GridPoint(x, y));
            Assert.AreEqual(x + 0.5f, cell.CenterX);
            Assert.AreEqual(y + 0.5f, cell.CenterY);
        }

        [Test]
        public void Importer_CenterPivotArt_LandsOnCellCenter() {
            // 지금 상자 그림: 40×40, PPU 40, 피벗 Center → 그림 중심 = transform (offset 0)
            var cell = GridRect.Cell(new GridPoint(49, 15));
            float x = CellAlign.PivotFor(cell.CenterX, 0f), y = CellAlign.PivotFor(cell.CenterY, 0f);
            Assert.IsTrue(CellAlign.IsCentered(x) && CellAlign.IsCentered(y), $"({x},{y})");
            Assert.AreEqual(SnapKind.AlreadyCentered, World2BoxSnap.Plan(x, y).Kind);
        }

        [Test]
        public void Importer_OldBottomPivotArt_ExplainsWorld2Offset() {
            // 예전 Main/BoxStage2 그림: PPU 100, 35×40px, 피벗 Bottom → 그림 중심이 transform보다 (+0.005, +0.2)
            var cell = GridRect.Cell(new GridPoint(49, 15));
            float x = CellAlign.PivotFor(cell.CenterX, 0.005f), y = CellAlign.PivotFor(cell.CenterY, 0.2f);
            Assert.AreEqual(49.495f, x, 1e-4f);
            Assert.AreEqual(15.3f, y, 1e-4f);
        }

        // ---- 월드2 상자 Snap ----

        [Test]
        public void Snap_World2OldPosition_MovesByExpected() {
            var plan = World2BoxSnap.Plan(49.495f, 15.3f);
            Assert.AreEqual(SnapKind.Move, plan.Kind);
            Assert.AreEqual(49.5f, plan.TargetX, 1e-5f);
            Assert.AreEqual(15.5f, plan.TargetY, 1e-5f);
            Assert.AreEqual(World2BoxSnap.ExpectedDx, plan.Dx, 1e-4f);
            Assert.AreEqual(World2BoxSnap.ExpectedDy, plan.Dy, 1e-4f);
        }

        [Test]
        public void Snap_LargeCoordinates_StillExpected() {
            Assert.AreEqual(SnapKind.Move, World2BoxSnap.Plan(93.495f, 14.3f).Kind);
        }

        [Test]
        public void Snap_AlreadyCentered_NotMoved() {
            Assert.AreEqual(SnapKind.AlreadyCentered, World2BoxSnap.Plan(30.5f, 13.5f).Kind);
            Assert.AreEqual(SnapKind.AlreadyCentered, World2BoxSnap.Plan(-2.5f, -0.5f).Kind);
        }

        [TestCase(49.495f, 15.0f)]   // 바닥 기준
        [TestCase(49.2f, 15.3f)]     // x가 다르게 어긋남
        [TestCase(49.495f, 15.8f)]   // 다른 방향
        public void Snap_OtherOffsets_AreUnexpected(float x, float y) {
            Assert.AreEqual(SnapKind.Unexpected, World2BoxSnap.Plan(x, y).Kind);
        }

        // ---- 교체 개수 검증 ----

        [Test]
        public void Rebind_AllReplaced_Passes() {
            Assert.IsTrue(InstanceRebindCheck.Verify(true, originalBefore: 106, variantBefore: 0, originalAfter: 0, variantAfter: 106).Ok);
        }

        [Test]
        public void Rebind_ExistingVariants_AreAddedToExpected() {
            Assert.IsTrue(InstanceRebindCheck.Verify(true, 4, 2, 0, 6).Ok);
            Assert.IsFalse(InstanceRebindCheck.Verify(true, 4, 2, 0, 4).Ok);
        }

        [Test]
        public void Rebind_VariantNotLoaded_Fails() {
            Assert.IsFalse(InstanceRebindCheck.Verify(false, 4, 0, 0, 4).Ok);
        }

        [Test]
        public void Rebind_OriginalLeft_Fails() {
            var r = InstanceRebindCheck.Verify(true, 4, 0, 1, 3);
            Assert.IsFalse(r.Ok);
            StringAssert.Contains("실제 1", r.Error);
        }

        [Test]
        public void Rebind_InstancesLost_Fails_WithExpectedAndActual() {
            var r = InstanceRebindCheck.Verify(true, 9, 0, 0, 7);
            Assert.IsFalse(r.Ok);
            StringAssert.Contains("기대 9", r.Error);
            StringAssert.Contains("실제 7", r.Error);
        }
    }
}

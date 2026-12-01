using System.Collections.Generic;
using System.Linq;
using LDY.StageImport.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public sealed class WorldObjectMapTests {
        private static readonly CellReady AllReady = _ => true;
        private static readonly CellReady NoneReady = _ => false;
        private static readonly WorldObjectKind[] All = WorldObjectMap.KindInfos.Select(i => i.Kind).ToArray();
        private const string Hes = "Assets/HES/prefab/";

        // ---- 표 모양 ----

        [Test]
        public void Box_IsFirstEntry_AndMatchesWorldBoxMap() {
            Assert.AreEqual(WorldObjectKind.Box, WorldObjectMap.All[0].Kind);
            Assert.AreEqual(WorldObjectKind.Box, WorldObjectMap.KindInfos[0].Kind);
            foreach (var cell in WorldObjectMap.OfKind(WorldObjectKind.Box)) {
                var spec = WorldBoxMap.SpecFor(cell.World, out var fellBack);
                Assert.IsFalse(fellBack);
                Assert.AreEqual(cell.VariantPath, spec.VariantPath);
                Assert.AreEqual(cell.BasePath, spec.BasePath);
                Assert.AreEqual(cell.Parts[0].ArtPath, spec.ArtPath);
                Assert.AreEqual(PartFit.OneCell, cell.Parts[0].Fit);
            }
        }

        [Test]
        public void KindAndWorld_AreUnique() {
            var keys = WorldObjectMap.All.Select(c => (c.Kind, c.World)).ToList();
            Assert.AreEqual(keys.Count, keys.Distinct().Count());
        }

        [Test]
        public void SharedBase_IsOnlyDoorAndButtonDoor_TellApartByCustomName() {
            var shared = WorldObjectMap.All.GroupBy(c => (c.BasePath, c.World)).Where(g => g.Count() > 1).ToList();
            foreach (var g in shared)
                CollectionAssert.AreEquivalent(new[] { WorldObjectKind.Door, WorldObjectKind.ButtonDoor }, g.Select(c => c.Kind).ToArray());

            const string door = Hes + "StandardDoor.prefab";
            Assert.IsTrue(WorldObjectMap.TryByBase(door, 3, "문", out var plain));
            Assert.AreEqual(WorldObjectKind.Door, plain.Kind);
            Assert.IsTrue(WorldObjectMap.TryByBase(door, 3, "버튼 문", out var button));
            Assert.AreEqual(WorldObjectKind.ButtonDoor, button.Kind);
            Assert.IsFalse(WorldObjectMap.TryByBase(door, 3, out _));            // 이름 없이는 못 고름
            Assert.IsFalse(WorldObjectMap.TryByBase(door, 3, "레버", out _));     // 다른 종류 이름
        }

        [Test]
        public void Door_And_ButtonDoor_SameArt_DifferentTint() {
            foreach (var world in new[] { 2, 3 }) {
                Assert.IsTrue(WorldObjectMap.TryGet(WorldObjectKind.Door, world, out var door));
                Assert.IsTrue(WorldObjectMap.TryGet(WorldObjectKind.ButtonDoor, world, out var button));
                Assert.AreEqual(door.Parts[0].ArtPath, button.Parts[0].ArtPath);
                Assert.AreNotEqual(door.VariantPath, button.VariantPath);
            }

            Assert.AreEqual("#FF8CFB", WorldObjectMap.Info(WorldObjectKind.Door).Tint.Value.Hex);        // #ff00f7을 흰색 쪽으로 55%
            Assert.AreEqual("#B0CAB5", WorldObjectMap.Info(WorldObjectKind.ButtonDoor).Tint.Value.Hex);  // #4f8a5b을 흰색 쪽으로 55%
            Assert.IsNull(WorldObjectMap.Info(WorldObjectKind.SignalBlock).Tint);
        }

        [Test]
        public void Tint_Lighten_Endpoints() {
            Assert.AreEqual("#FF00F7", TintColor.Lighten("#ff00f7", 0f).Hex);
            Assert.AreEqual("#FFFFFF", TintColor.Lighten("#4f8a5b", 1f).Hex);
        }

        [Test]
        public void Rebind_Door_PicksKindFromSceneGroup() {
            const string door = Hes + "StandardDoor.prefab";
            var name = WorldObjectRules.CustomNameFromAncestors(new[] { "버튼 문_group", "버튼 문", "Custom", "Imported Objects" });
            Assert.AreEqual("버튼 문", name);
            Assert.AreEqual(WorldObjectKind.ButtonDoor, WorldObjectRules.RebindInstance(door, 3, All, AllReady, name).Kind);
            Assert.AreEqual(WorldObjectKind.Door,
                WorldObjectRules.RebindInstance(door, 2, All, AllReady, WorldObjectRules.CustomNameFromAncestors(new[] { "문_group", "문", "Custom" })).Kind);
            Assert.IsNull(WorldObjectRules.RebindInstance(door, 2, All, AllReady, null));
            Assert.IsNull(WorldObjectRules.CustomNameFromAncestors(new[] { "Custom", "Imported Objects" }));
        }

        [Test]
        public void SameArt_HasOnePivot() {
            foreach (var group in WorldObjectMap.All.SelectMany(c => c.Parts).GroupBy(p => p.ArtPath))
                Assert.AreEqual(1, group.Select(p => p.Pivot).Distinct().Count(), group.Key);
        }

        [Test]
        public void Variants_AreLdyPrefabs_NamedByKindAndWorld() {
            foreach (var cell in WorldObjectMap.All) {
                StringAssert.StartsWith("Assets/LDY/Prefab/Objects/", cell.VariantPath);
                StringAssert.EndsWith($"{cell.Kind}Stage{cell.World}_LDY.prefab", cell.VariantPath);
            }
        }

        [Test]
        public void EveryKind_HasInfo() {
            foreach (var kind in All) Assert.IsNotNull(WorldObjectMap.Info(kind), kind.ToString());
        }

        // ---- 종류 × 월드 조회 ----

        [TestCase(WorldObjectKind.SignalBlock, 1, "stage1_music_objects/signal_block.aseprite", "on")]
        [TestCase(WorldObjectKind.SignalBlock, 2, "stage2_explorer_objects/tree_row_block.aseprite", "on")]
        [TestCase(WorldObjectKind.FakeBlock, 3, "stage3_recycle_objects/fake_block.aseprite", "dark")]
        [TestCase(WorldObjectKind.RealBlock, 3, "stage3_recycle_objects/real_block.aseprite", "dark")]
        public void Lookup_StillArt(WorldObjectKind kind, int world, string artSuffix, string tag) {
            Assert.IsTrue(WorldObjectMap.TryGet(kind, world, out var cell));
            StringAssert.EndsWith(artSuffix, cell.Parts[0].ArtPath);
            Assert.AreEqual(tag, cell.Parts[0].StillTag);
            Assert.IsNull(cell.Parts[0].LoopTag);
        }

        [TestCase(WorldObjectKind.BoxButton, 2, "drop_zone.aseprite", "idle", PlaceAnchor.Bottom)]
        [TestCase(WorldObjectKind.LrEnemy, 2, "bug_enemy.aseprite", "walk", PlaceAnchor.Bottom)]
        [TestCase(WorldObjectKind.DarkOnlyBlock, 3, "dark_only_block.aseprite", "idle", PlaceAnchor.Center)]
        public void Lookup_LoopArt(WorldObjectKind kind, int world, string artSuffix, string tag, PlaceAnchor anchor) {
            Assert.IsTrue(WorldObjectMap.TryGet(kind, world, out var cell));
            StringAssert.EndsWith(artSuffix, cell.Parts[0].ArtPath);
            Assert.AreEqual(tag, cell.Parts[0].LoopTag);
            Assert.AreEqual(anchor, cell.Anchor);
        }

        [Test]
        public void Lookup_Elevator_HasPlatformAndSwitchParts() {
            Assert.IsTrue(WorldObjectMap.TryGet(WorldObjectKind.Elevator, 2, out var cell));
            Assert.AreEqual(Hes + "Elevator.prefab", cell.BasePath);
            CollectionAssert.AreEqual(new[] { "platform", "Switch" }, cell.Parts.Select(p => p.RendererPath).ToArray());
            Assert.AreEqual(PartFit.TileOriginalWidth, cell.Parts[0].Fit);
            StringAssert.EndsWith("scroll_thumb.aseprite", cell.Parts[0].ArtPath);
            StringAssert.EndsWith("scroll_arrow_up.aseprite", cell.Parts[1].ArtPath);
        }

        [TestCase(2, "stage2_explorer_objects/door.aseprite")]
        [TestCase(3, "stage3_recycle_objects/door.aseprite")]
        public void Door_IsNineSliceTiled_KeepsSceneSize_CenterPivot(int world, string artSuffix) {
            foreach (var kind in new[] { WorldObjectKind.Door, WorldObjectKind.ButtonDoor }) {
                Assert.IsTrue(WorldObjectMap.TryGet(kind, world, out var cell));
                var part = cell.Parts[0];
                StringAssert.EndsWith(artSuffix, part.ArtPath);
                Assert.AreEqual(PartFit.TiledKeepSceneSize, part.Fit);
                Assert.AreEqual(ArtPivot.Center, part.Pivot);
                Assert.AreEqual(new ArtBorder(4, 8, 10, 4), part.Border);   // L4 R8 T10 B4
            }
        }

        [Test]
        public void OnlyDoors_HaveBorder() {
            foreach (var cell in WorldObjectMap.All)
                Assert.AreEqual(cell.Kind == WorldObjectKind.Door || cell.Kind == WorldObjectKind.ButtonDoor, !cell.Parts[0].Border.IsZero, cell.ToString());
        }

        [TestCase(2)]
        [TestCase(3)]
        public void Lever_UsesOffOnly(int world) {
            Assert.IsTrue(WorldObjectMap.TryGet(WorldObjectKind.Lever, world, out var cell));
            Assert.AreEqual("off", cell.Parts[0].StillTag);
            Assert.IsNull(cell.Parts[0].LoopTag);
        }

        [TestCase(WorldObjectKind.Lever, 1)]
        [TestCase(WorldObjectKind.Elevator, 1)]
        [TestCase(WorldObjectKind.DarkOnlyBlock, 2)]
        public void Lookup_MissingWorld_IsFalse(WorldObjectKind kind, int world) {
            Assert.IsFalse(WorldObjectMap.TryGet(kind, world, out var cell));
            Assert.IsNull(cell);
        }

        [Test]
        public void NewBaseKinds_UseLdyBase() {
            foreach (var kind in new[] { WorldObjectKind.DarkOnlyBlock, WorldObjectKind.BoxButton }) {
                var info = WorldObjectMap.Info(kind);
                Assert.IsTrue(info.HasNewBase, kind.ToString());
                foreach (var cell in WorldObjectMap.OfKind(kind)) Assert.AreEqual(info.NewBasePath, cell.BasePath);
            }
        }

        [Test]
        public void OnlyLrEnemy_IsHazard() {
            // 툴 col=hazard인 것은 좌우 적뿐 (분홍 블록이 StageDeathZone이었다)
            CollectionAssert.AreEquivalent(new[] { WorldObjectKind.LrEnemy },
                WorldObjectMap.All.Where(c => c.Hazard).Select(c => c.Kind).Distinct().ToArray());
        }

        [TestCase("어두울때만 보이는 블록", WorldObjectKind.DarkOnlyBlock)]
        [TestCase("어두울 때만 보이는 블록", WorldObjectKind.DarkOnlyBlock)]
        [TestCase("좌우 적", WorldObjectKind.LrEnemy)]
        [TestCase("상자로만 누를 수 있는 버튼", WorldObjectKind.BoxButton)]
        [TestCase("스위치", WorldObjectKind.Lever)]
        [TestCase("버튼 문", WorldObjectKind.ButtonDoor)]
        [TestCase("문", WorldObjectKind.Door)]
        public void CustomName_FindsKind(string name, WorldObjectKind kind) {
            Assert.IsTrue(WorldObjectMap.TryKindByCustomName(name, out var found));
            Assert.AreEqual(kind, found);
        }

        [Test]
        public void UnknownCustomName_FindsNothing() {
            Assert.IsFalse(WorldObjectMap.TryKindByCustomName("공격하는 무언가?", out _));
            Assert.IsFalse(WorldObjectMap.TryKindByCustomName("", out _));
        }

        // ---- 임포터: 빈칸이면 원본 유지 ----

        [Test]
        public void Importer_ReadyCell_UsesWorldVariant() {
            var path = WorldObjectRules.PrefabFor("신호가 가면 사라지는 블록", Hes + "SwitchToInvisibleDoor.prefab", 2, AllReady, out var cell);
            Assert.AreEqual(WorldObjectKind.SignalBlock, cell.Kind);
            Assert.AreEqual(cell.VariantPath, path);
        }

        [Test]
        public void Importer_BlankCell_KeepsOriginal() {
            var original = Hes + "SwitchToInvisibleDoor.prefab";
            Assert.AreEqual(original, WorldObjectRules.PrefabFor("신호가 가면 사라지는 블록", original, 3, NoneReady, out _));
        }

        [Test]
        public void Importer_NoCellForWorld_KeepsOriginal() {
            var original = Hes + "Switch.prefab";
            Assert.AreEqual(original, WorldObjectRules.PrefabFor("레버", original, 1, AllReady, out var cell));
            Assert.IsNull(cell);
        }

        [Test]
        public void Importer_HandPickedPrefab_IsNotReplaced() {
            const string mine = "Assets/KBG/MyDoor.prefab";
            Assert.AreEqual(mine, WorldObjectRules.PrefabFor("문", mine, 2, AllReady, out var cell));
            Assert.IsNull(cell);
        }

        [Test]
        public void Importer_PinkEntry_UsesVariantByName_OrStaysPink() {
            Assert.AreEqual(WorldObjectPaths.Variant("DarkOnlyBlock", 3),
                WorldObjectRules.PrefabFor("어두울때만 보이는 블록", null, 3, AllReady, out _));
            Assert.IsNull(WorldObjectRules.PrefabFor("어두울때만 보이는 블록", null, 3, NoneReady, out _));
            Assert.IsNull(WorldObjectRules.PrefabFor("상자로만 누를 수 있는 버튼", null, 3, cell => cell.World != 3, out _));
        }

        // ---- Rebind: 대상 종류만 ----

        [Test]
        public void Rebind_OnlySelectedKinds() {
            var signalOnly = new List<WorldObjectKind> { WorldObjectKind.SignalBlock };
            Assert.IsNotNull(WorldObjectRules.RebindInstance(Hes + "SwitchToInvisibleDoor.prefab", 2, signalOnly, AllReady));
            Assert.IsNull(WorldObjectRules.RebindInstance(Hes + "FakeBlock.prefab", 3, signalOnly, AllReady));
            Assert.IsNull(WorldObjectRules.RebindInstance(WorldObjectPaths.MainBoxStage2, 2, signalOnly, AllReady));
            Assert.IsNull(WorldObjectRules.RebindPlaceholder("Temp_어두울때만 보이는 블록", 3, signalOnly, AllReady));
        }

        [Test]
        public void Rebind_BlankCell_KeepsOriginal() {
            Assert.IsNull(WorldObjectRules.RebindInstance(Hes + "Switch.prefab", 2, All, NoneReady));
            Assert.IsNull(WorldObjectRules.RebindPlaceholder("Temp_상자로만 누를 수 있는 버튼", 3, All, NoneReady));
        }

        [Test]
        public void Rebind_BoxBaseMustMatchWorld() {
            var box = new[] { WorldObjectKind.Box };
            Assert.AreEqual(WorldObjectPaths.Variant("Box", 2), WorldObjectRules.RebindInstance(WorldObjectPaths.MainBoxStage2, 2, box, AllReady).VariantPath);
            Assert.IsNull(WorldObjectRules.RebindInstance(WorldObjectPaths.MainBox, 2, box, AllReady));
            Assert.AreEqual(WorldObjectPaths.Variant("Box", 3), WorldObjectRules.RebindInstance(WorldObjectPaths.MainBox, 3, box, AllReady).VariantPath);
        }

        [Test]
        public void Rebind_Placeholder_ByTempName() {
            var dark = new[] { WorldObjectKind.DarkOnlyBlock };
            Assert.AreEqual(WorldObjectKind.DarkOnlyBlock, WorldObjectRules.RebindPlaceholder("Temp_어두울때만 보이는 블록", 3, dark, AllReady).Kind);
            Assert.IsNull(WorldObjectRules.RebindPlaceholder("Temp_어두울때만 보이는 블록", 2, dark, AllReady));   // 2월드 칸 없음
            Assert.IsNull(WorldObjectRules.RebindPlaceholder("어두울때만 보이는 블록", 3, dark, AllReady));        // Temp_ 아님
            Assert.IsNull(WorldObjectRules.RebindPlaceholder("Temp_공격하는 무언가?", 2, All, AllReady));
            Assert.AreEqual(WorldObjectKind.LrEnemy, WorldObjectRules.RebindPlaceholder("Temp_좌우 적", 2, All, AllReady).Kind);
        }

        [Test]
        public void Rebind_ReadyIsAskedPerCell() {
            CellReady onlyWorld2 = cell => cell.World == 2;
            Assert.IsNotNull(WorldObjectRules.RebindInstance(Hes + "SwitchToInvisibleDoor.prefab", 2, All, onlyWorld2));
            Assert.IsNull(WorldObjectRules.RebindInstance(Hes + "SwitchToInvisibleDoor.prefab", 1, All, onlyWorld2));
        }
    }
}

using LDY.StageImport.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace LDY.Tests {
    public sealed class GroundSwapCheckTests {
        // ---- 순수 함수 ----

        [Test]
        public void AllMoved_Passes() {
            Assert.IsTrue(GroundSwapCheck.Verify(true, fromBefore: 134, toBefore: 0, fromAfter: 0, toAfter: 134).Ok);
        }

        [Test]
        public void ExistingToCells_AreAddedToExpected() {
            Assert.IsTrue(GroundSwapCheck.Verify(true, 10, 5, 0, 15).Ok);
            Assert.IsFalse(GroundSwapCheck.Verify(true, 10, 5, 0, 10).Ok);
        }

        [Test]
        public void ToNotLoaded_Fails() {
            var r = GroundSwapCheck.Verify(false, 134, 0, 0, 0);
            Assert.IsFalse(r.Ok);
            StringAssert.Contains("to", r.Error);
        }

        [Test]
        public void CellsErased_Fails_WithExpectedAndActual() {
            // 이번 버그: from 칸은 0이 됐지만 to 칸도 0 (지워짐)
            var r = GroundSwapCheck.Verify(true, 134, 0, 0, 0);
            Assert.IsFalse(r.Ok);
            StringAssert.Contains("134", r.Error);
            StringAssert.Contains("실제 0", r.Error);
        }

        [Test]
        public void FromLeft_Fails() {
            Assert.IsFalse(GroundSwapCheck.Verify(true, 10, 0, 3, 7).Ok);
        }

        // ---- 메모리상 Tilemap ----

        GameObject _grid;
        Tilemap _tm;
        Tile _from, _to;

        [SetUp]
        public void SetUp() {
            _grid = new GameObject("Grid", typeof(Grid));
            var go = new GameObject("Ground", typeof(Tilemap));
            go.transform.SetParent(_grid.transform);
            _tm = go.GetComponent<Tilemap>();
            _from = ScriptableObject.CreateInstance<Tile>();
            _to = ScriptableObject.CreateInstance<Tile>();
        }

        [TearDown]
        public void TearDown() {
            Object.DestroyImmediate(_grid);
            if (_from != null) Object.DestroyImmediate(_from);
            if (_to != null) Object.DestroyImmediate(_to);
        }

        static int Count(Tilemap tm, TileBase tile) {
            if (tile == null) return 0;
            int n = 0;
            foreach (var c in tm.cellBounds.allPositionsWithin) if (tm.GetTile(c) == tile) n++;
            return n;
        }

        void Fill(int n) {
            for (int i = 0; i < n; i++) _tm.SetTile(new Vector3Int(i % 7, i / 7, 0), _from);
        }

        [Test]
        public void Tilemap_SwapTile_FromN_ToN_Passes() {
            Fill(20);
            int fromBefore = Count(_tm, _from), toBefore = Count(_tm, _to);
            _tm.SwapTile(_from, _to);
            var r = GroundSwapCheck.Verify(_to != null, fromBefore, toBefore, Count(_tm, _from), Count(_tm, _to));
            Assert.AreEqual(20, fromBefore);
            Assert.IsTrue(r.Ok, r.Error);
        }

        [Test]
        public void Tilemap_DestroyedTo_Fails() {
            Fill(20);
            int fromBefore = Count(_tm, _from), toBefore = Count(_tm, _to);
            Object.DestroyImmediate(_to);   // OpenScene 언로드로 파괴된 상황 재현
            Assert.IsTrue(_to == null);
            var r = GroundSwapCheck.Verify(_to != null, fromBefore, toBefore, Count(_tm, _from), Count(_tm, _to));
            Assert.IsFalse(r.Ok);
        }

        [Test]
        public void Tilemap_SwapToNull_ErasesCells_AndFails() {
            Fill(20);
            int fromBefore = Count(_tm, _from);
            _tm.SwapTile(_from, null);   // 버그 때 실제로 일어난 일: 칸이 지워짐
            var r = GroundSwapCheck.Verify(true, fromBefore, 0, Count(_tm, _from), Count(_tm, _to));
            Assert.AreEqual(0, _tm.GetUsedTilesCount());
            Assert.IsFalse(r.Ok);
        }
    }
}

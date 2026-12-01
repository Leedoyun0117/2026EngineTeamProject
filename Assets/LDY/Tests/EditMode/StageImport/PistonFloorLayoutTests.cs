using System;
using System.Collections.Generic;
using System.Linq;
using LDY.StageImport.Core;
using NUnit.Framework;

namespace LDY.Tests {
    // 바닥 고정(Up) 배치와 방향 자동 판단.
    public sealed class PistonFloorLayoutTests {
        private const int MapHeight = 12;

        private static List<GridPoint> Rect(int x, int y, int w, int h) =>
            Enumerable.Range(0, w).SelectMany(dx => Enumerable.Range(0, h).Select(dy => new GridPoint(x + dx, y + dy))).ToList();

        private static Func<int, int, bool> Rows(params int[] ys) => (_, y) => ys.Contains(y);

        [Test]
        public void FromFloor_AnchorIsFloorTop_RodUpToHeadBottom() {
            // 바닥 칸 y=1(윗면 2), 머리 y 5~6
            var layout = PistonClusterLayout.From(Rect(3, 5, 2, 2), Rows(1), MapHeight, null, true);
            Assert.IsTrue(layout.FromFloor);
            Assert.AreEqual(4f, layout.AnchorX);
            Assert.AreEqual(2f, layout.AnchorY);
            Assert.AreEqual(3f, layout.RodLength);
        }

        [Test]
        public void FromFloor_TouchingFloor_RodLengthZero() {
            var layout = PistonClusterLayout.From(Rect(0, 2, 3, 1), Rows(1), MapHeight, null, true);
            Assert.AreEqual(2f, layout.AnchorY);
            Assert.AreEqual(0f, layout.RodLength);
        }

        [Test]
        public void FromFloor_NoFloor_AnchorsAtMapBottom() {
            var layout = PistonClusterLayout.From(Rect(0, 4, 1, 1), (_, __) => false, MapHeight, null, true);
            Assert.AreEqual(0f, layout.AnchorY);
            Assert.AreEqual(4f, layout.RodLength);
        }

        [Test]
        public void FromFloor_PillarCellsBelow_OneRodPerColumn() {
            var pillars = new HashSet<(int, int)> { (0, 3), (2, 2) };
            var layout = PistonClusterLayout.From(Rect(0, 4, 3, 1), Rows(1), MapHeight, (x, y) => pillars.Contains((x, y)), true);
            CollectionAssert.AreEqual(new[] { 0.5f, 2.5f }, layout.RodXs);
            Assert.AreEqual(2f, layout.AnchorY);
        }

        [Test]
        public void Default_IsStillCeiling() {
            var layout = PistonClusterLayout.From(Rect(0, 4, 1, 1), Rows(1, 9), MapHeight);
            Assert.IsFalse(layout.FromFloor);
            Assert.AreEqual(9f, layout.AnchorY);
            Assert.AreEqual(4f, layout.RodLength);
        }

        [Test]
        public void Guess_CeilingAbove_IsDown() {
            Assert.IsFalse(PistonClusterLayout.Guess(Rect(0, 4, 3, 2), Rows(1, 9), MapHeight, null).FromFloor);
        }

        [Test]
        public void Guess_FloorBelow_NothingAbove_IsUp() {
            var guess = PistonClusterLayout.Guess(Rect(0, 4, 3, 2), Rows(1), MapHeight, null);
            Assert.IsTrue(guess.FromFloor);
            StringAssert.Contains("바닥", guess.Reason);
        }

        [Test]
        public void Guess_Nothing_DefaultsToDown() {
            Assert.IsFalse(PistonClusterLayout.Guess(Rect(0, 4, 1, 1), (_, __) => false, MapHeight, null).FromFloor);
        }

        [Test]
        public void Guess_PillarBelowOnly_IsUp_EvenWithCeiling() {
            var guess = PistonClusterLayout.Guess(Rect(0, 4, 1, 1), Rows(1, 9), MapHeight, (x, y) => y == 3);
            Assert.IsTrue(guess.FromFloor);
        }
    }
}

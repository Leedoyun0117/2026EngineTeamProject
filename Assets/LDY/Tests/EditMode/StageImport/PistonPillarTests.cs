using System;
using System.Collections.Generic;
using System.Linq;
using LDY.StageImport.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public sealed class PistonPillarTests {
        private const int MapHeight = 12;

        private static List<GridPoint> Rect(int x, int y, int w, int h) =>
            Enumerable.Range(0, w).SelectMany(dx => Enumerable.Range(0, h).Select(dy => new GridPoint(x + dx, y + dy))).ToList();

        private static Func<int, int, bool> SolidRow(int y) => (_, cy) => cy == y;
        private static Func<int, int, bool> At(params (int x, int y)[] cells) => (x, y) => cells.Contains((x, y));

        [Test]
        public void NoPillarCells_OneRodAtCenter() {
            var layout = PistonClusterLayout.From(Rect(2, 4, 4, 1), SolidRow(10), MapHeight, (_, __) => false);
            CollectionAssert.AreEqual(new[] { 4f }, layout.RodXs);
        }

        [Test]
        public void OldOverload_OneRodAtCenter() {
            var layout = PistonClusterLayout.From(Rect(2, 4, 3, 1), SolidRow(10), MapHeight);
            CollectionAssert.AreEqual(new[] { 3.5f }, layout.RodXs);
        }

        [Test]
        public void PillarCells_RodPerColumn() {
            // 머리 x 2~6, 기둥 칸 x 2와 6(머리 위 여러 칸)
            var pillar = At((2, 5), (2, 6), (6, 5), (6, 6), (6, 7));
            var layout = PistonClusterLayout.From(Rect(2, 4, 5, 1), SolidRow(10), MapHeight, pillar);
            CollectionAssert.AreEqual(new[] { 2.5f, 6.5f }, layout.RodXs);
            Assert.AreEqual(4.5f, layout.AnchorX);   // 루트(고정점)는 여전히 머리 가운데
            Assert.AreEqual(10f, layout.AnchorY);
        }

        [Test]
        public void PillarOutsideHeadColumns_Ignored() {
            var layout = PistonClusterLayout.From(Rect(2, 4, 3, 1), SolidRow(10), MapHeight, At((1, 5), (5, 5)));
            CollectionAssert.AreEqual(new[] { 3.5f }, layout.RodXs);
        }

        [Test]
        public void PillarAboveCeiling_Ignored() {
            // 천장(y 8) 위의 기둥 칸은 다른 구조물 것
            var layout = PistonClusterLayout.From(Rect(0, 4, 3, 1), SolidRow(8), MapHeight, At((0, 9)));
            CollectionAssert.AreEqual(new[] { 1.5f }, layout.RodXs);
        }

        [Test]
        public void PillarBelowHead_Ignored() {
            var layout = PistonClusterLayout.From(Rect(0, 4, 3, 1), SolidRow(8), MapHeight, At((0, 2)));
            CollectionAssert.AreEqual(new[] { 1.5f }, layout.RodXs);
        }

        [Test]
        public void Pillars_CeilingIsLowestOverPillarColumns() {
            Func<int, int, bool> solid = (x, y) => (x == 0 && y == 7) || (x != 0 && y == 10);
            var layout = PistonClusterLayout.From(Rect(0, 4, 3, 1), solid, MapHeight, At((0, 5), (2, 5)));
            CollectionAssert.AreEqual(new[] { 0.5f, 2.5f }, layout.RodXs);
            Assert.AreEqual(7f, layout.AnchorY);
        }
    }
}

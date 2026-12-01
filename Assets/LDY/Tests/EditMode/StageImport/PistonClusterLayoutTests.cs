using System;
using System.Collections.Generic;
using System.Linq;
using LDY.StageImport.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public sealed class PistonClusterLayoutTests {
        private const int MapHeight = 12;

        private static List<GridPoint> Rect(int x, int y, int w, int h) =>
            Enumerable.Range(0, w).SelectMany(dx => Enumerable.Range(0, h).Select(dy => new GridPoint(x + dx, y + dy))).ToList();

        private static Func<int, int, bool> SolidRow(int y) => (_, cy) => cy == y;

        [Test]
        public void SingleCell_HeadIsOneByOne_RodReachesCeiling() {
            var layout = PistonClusterLayout.From(Rect(3, 5, 1, 1), SolidRow(9), MapHeight);
            Assert.AreEqual(new GridRect(3, 5, 1, 1), layout.Head);
            Assert.AreEqual(3.5f, layout.AnchorX);
            Assert.AreEqual(9f, layout.AnchorY);
            Assert.AreEqual(3f, layout.RodLength);
            Assert.IsTrue(layout.IsRectangle);
        }

        [Test]
        public void Cluster_SizeBecomesHeadSize() {
            var layout = PistonClusterLayout.From(Rect(2, 4, 4, 3), SolidRow(10), MapHeight);
            Assert.AreEqual(4, layout.Head.Width);
            Assert.AreEqual(3, layout.Head.Height);
            Assert.AreEqual(4f, layout.AnchorX);
            Assert.AreEqual(3f, layout.RodLength);
        }

        [Test]
        public void TouchingCeiling_RodLengthZero() {
            var layout = PistonClusterLayout.From(Rect(0, 6, 2, 2), SolidRow(8), MapHeight);
            Assert.AreEqual(0f, layout.RodLength);
        }

        [Test]
        public void NoCeiling_UsesMapTop() {
            var layout = PistonClusterLayout.From(Rect(0, 6, 1, 1), (_, __) => false, MapHeight);
            Assert.AreEqual(MapHeight, layout.AnchorY);
        }

        [Test]
        public void EvenWidth_UsesLowestCeilingOverMiddleColumns() {
            Func<int, int, bool> solid = (x, y) => (x == 2 && y == 9) || (x == 1 && y == 11);
            var layout = PistonClusterLayout.From(Rect(1, 5, 2, 1), solid, MapHeight);
            Assert.AreEqual(9f, layout.AnchorY);
        }

        [Test]
        public void CeilingOverEdgeColumnOnly_IsIgnored() {
            Func<int, int, bool> solid = (x, y) => x == 0 && y == 7;
            var layout = PistonClusterLayout.From(Rect(0, 5, 3, 1), solid, MapHeight);
            Assert.AreEqual(MapHeight, layout.AnchorY);
        }

        [Test]
        public void SolidBelowCluster_IsNotCeiling() {
            Func<int, int, bool> solid = (_, y) => y == 2;
            var layout = PistonClusterLayout.From(Rect(0, 5, 1, 1), solid, MapHeight);
            Assert.AreEqual(MapHeight, layout.AnchorY);
        }

        [Test]
        public void LShape_UsesBoundingRect_AndFlagsIt() {
            var cells = new List<GridPoint> { new GridPoint(0, 5), new GridPoint(1, 5), new GridPoint(0, 6) };
            var layout = PistonClusterLayout.From(cells, SolidRow(10), MapHeight);
            Assert.AreEqual(new GridRect(0, 5, 2, 2), layout.Head);
            Assert.IsFalse(layout.IsRectangle);
        }

        [Test]
        public void Empty_Throws() {
            Assert.Throws<ArgumentException>(() => PistonClusterLayout.From(new List<GridPoint>(), SolidRow(9), MapHeight));
        }
    }
}

using LDY.Hud.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public class CueStackTests {
        private const float Half = 0.4f;
        private const float Reach = 0.8f;

        private static HudRect Cell(int x, int y) => new HudRect(x, y, 1f, 1f);

        [Test]
        public void NothingAbove_KeepsTop() {
            var lifted = CueStack.Lift(Cell(0, 0), new[] { Cell(1, 0), Cell(-1, 0) }, Half, Reach);
            Assert.That(lifted.Top, Is.EqualTo(1f).Within(1e-5f));
        }

        [Test]
        public void StackedTwoByTwo_BottomBubbleGoesAboveTopBox() {
            var others = new[] { Cell(1, 0), Cell(0, 1), Cell(1, 1) };
            var lifted = CueStack.Lift(Cell(0, 0), others, Half, Reach);
            Assert.That(lifted.Top, Is.EqualTo(2f).Within(1e-5f));
            Assert.That(lifted.CenterX, Is.EqualTo(0.5f).Within(1e-5f));
        }

        [Test]
        public void ColumnOfThree_ClimbsToTheTop() {
            var lifted = CueStack.Lift(Cell(0, 0), new[] { Cell(0, 2), Cell(0, 1) }, Half, Reach);
            Assert.That(lifted.Top, Is.EqualTo(3f).Within(1e-5f));
        }

        [Test]
        public void BoxAboveButOutOfBubbleReach_DoesNotLift() {
            var lifted = CueStack.Lift(Cell(0, 0), new[] { Cell(0, 3) }, Half, Reach);
            Assert.That(lifted.Top, Is.EqualTo(1f).Within(1e-5f));
        }

        [Test]
        public void BoxAboveWithinReach_Lifts() {
            var lifted = CueStack.Lift(Cell(0, 0), new[] { new HudRect(0f, 1.5f, 1f, 1f) }, Half, Reach);
            Assert.That(lifted.Top, Is.EqualTo(2.5f).Within(1e-5f));
        }

        [Test]
        public void NeighbourColumnOnly_DoesNotLift() {
            var lifted = CueStack.Lift(Cell(0, 0), new[] { Cell(1, 1) }, Half, Reach);
            Assert.That(lifted.Top, Is.EqualTo(1f).Within(1e-5f));
        }
    }
}

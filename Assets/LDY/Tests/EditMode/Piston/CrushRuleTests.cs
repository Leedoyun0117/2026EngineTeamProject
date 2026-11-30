using LDY.Piston;
using NUnit.Framework;

namespace LDY.Tests {
    // 머리 x 0~2. 플레이어 폭 0.7, 키 0.86.
    public sealed class CrushRuleTests {
        private static readonly CrushTolerance Tolerance = new CrushTolerance(0.15f, 0.05f, 0.05f);

        private static Span Head(float bottom) => new Span(0f, 2f, bottom, bottom + 2f);
        private static Span Player(float x, float feet) => new Span(x, x + 0.7f, feet, feet + 0.86f);

        [Test]
        public void PinnedUnderHead_OnFloor_Dies() {
            Assert.IsTrue(CrushRule.IsCrushed(true, Head(0.7f), Player(0.6f, 0f), 0f, Tolerance));
        }

        [Test]
        public void PinnedUnderHead_OnBox_Dies() {
            Assert.IsTrue(CrushRule.IsCrushed(true, Head(1.7f), Player(0.6f, 1f), 1f, Tolerance));
        }

        [Test]
        public void GapTallerThanPlayer_Survives() {
            Assert.IsFalse(CrushRule.IsCrushed(true, Head(1f), Player(0.6f, 0f), 0f, Tolerance));
        }

        [Test]
        public void TouchingSideOnly_Survives() {
            Assert.IsFalse(CrushRule.IsCrushed(true, Head(0.5f), Player(2f, 0f), 0f, Tolerance));
            Assert.IsFalse(CrushRule.IsCrushed(true, Head(0.5f), Player(1.9f, 0f), 0f, Tolerance));
        }

        [Test]
        public void StandingOnTop_Survives() {
            Assert.IsFalse(CrushRule.IsCrushed(true, Head(0.5f), Player(0.6f, 2.5f), 2.5f, Tolerance));
        }

        [Test]
        public void Rising_Survives() {
            Assert.IsFalse(CrushRule.IsCrushed(false, Head(0.7f), Player(0.6f, 0f), 0f, Tolerance));
        }

        [Test]
        public void Airborne_NoSupport_Survives() {
            Assert.IsFalse(CrushRule.IsCrushed(true, Head(1.5f), Player(0.6f, 0.7f), null, Tolerance));
        }

        [Test]
        public void NotYetTouching_Survives() {
            Assert.IsFalse(CrushRule.IsCrushed(true, Head(0.85f), Player(0.6f, 0f), null, Tolerance));
            Assert.IsFalse(CrushRule.IsCrushed(true, new Span(0f, 2f, 3f, 5f), Player(0.6f, 0f), 0f, Tolerance));
        }
    }
}

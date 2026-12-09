using NUnit.Framework;

namespace LDY.Tests {
    using LDY.Spider;

    public class SpiderFacingTests {
        [Test]
        public void FacesPlayerOnEitherSide() {
            Assert.AreEqual(-1, BodyFacing.Next(0, 61f, 67f, 0.25f));
            Assert.AreEqual(1, BodyFacing.Next(-1, 70f, 67f, 0.25f));
        }

        [Test]
        public void KeepsFacingInsideDeadZone() {
            Assert.AreEqual(-1, BodyFacing.Next(-1, 67.1f, 67f, 0.25f));
            Assert.AreEqual(1, BodyFacing.Next(1, 66.9f, 67f, 0.25f));
        }

        // 원본 그림이 오른쪽을 보므로 왼쪽을 볼 때만 flipX.
        [TestCase(-1, true, true)]
        [TestCase(1, true, false)]
        [TestCase(0, true, false)]
        [TestCase(-1, false, false)]
        [TestCase(1, false, true)]
        public void FlipXMatchesArtDirection(int facing, bool artFacesRight, bool expected) {
            Assert.AreEqual(expected, BodyFacing.FlipX(facing, artFacesRight));
        }
    }
}

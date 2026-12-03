using LDY.Alt.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public class FollowHoldTests {
        [Test]
        public void DrainReturnsEveryHeldItemOnceAndEmptiesTheHold() {
            var hold = new FollowHold<string, int>();
            Assert.IsTrue(hold.Hold("a", 1));
            Assert.IsTrue(hold.Hold("b", 2));
            Assert.IsTrue(hold.IsHolding);
            var items = hold.Drain();
            Assert.AreEqual(2, items.Count);
            Assert.AreEqual(1, items[0].Value);
            Assert.AreEqual(2, items[1].Value);
            Assert.IsFalse(hold.IsHolding);
            Assert.AreEqual(0, hold.Drain().Count);
        }

        [Test]
        public void HoldingTheSameKeyTwiceKeepsTheFirstValue() {
            var hold = new FollowHold<string, int>();
            Assert.IsTrue(hold.Hold("a", 7));
            Assert.IsFalse(hold.Hold("a", 0)); // 두 번째 값은 이미 비워 둔 값
            Assert.AreEqual(7, hold.Drain()[0].Value);
        }

        [Test]
        public void CanHoldAgainAfterDrain() {
            var hold = new FollowHold<string, int>();
            hold.Hold("a", 1);
            hold.Drain();
            Assert.IsTrue(hold.Hold("a", 5));
            Assert.AreEqual(5, hold.Drain()[0].Value);
        }

        [Test]
        public void NullValuesAreRemembered() {
            var hold = new FollowHold<string, string>();
            Assert.IsTrue(hold.Hold("a", null));
            Assert.AreEqual(1, hold.Drain().Count);
        }

        [Test]
        public void MapClampsInsideTheCameraRect() {
            Assert.IsTrue(PointerMapper.TryMap(-50f, 5000f, 1920f, 1080f, 0f, 0f, 1920f, 1080f, false, out var x, out var y));
            Assert.AreEqual(0f, x);
            Assert.AreEqual(1080f, y);
        }

        [Test]
        public void MapRespectsLetterboxedRect() {
            PointerMapper.TryMap(0f, 0f, 1920f, 1080f, 100f, 50f, 1720f, 980f, false, out var x, out var y);
            Assert.AreEqual(100f, x);
            Assert.AreEqual(50f, y);
        }

        [Test]
        public void MapScalesScreenToRenderTexture() {
            PointerMapper.TryMap(960f, 540f, 1920f, 1080f, 0f, 0f, 640f, 360f, true, out var x, out var y);
            Assert.AreEqual(320f, x, 1e-3f);
            Assert.AreEqual(180f, y, 1e-3f);
        }

        [Test]
        public void MapRejectsNonFiniteMouseAndEmptyScreen() {
            Assert.IsFalse(PointerMapper.TryMap(float.NaN, 0f, 1920f, 1080f, 0f, 0f, 1920f, 1080f, false, out _, out _));
            Assert.IsFalse(PointerMapper.TryMap(float.PositiveInfinity, 0f, 1920f, 1080f, 0f, 0f, 1920f, 1080f, false, out _, out _));
            Assert.IsFalse(PointerMapper.TryMap(0f, 0f, 0f, 0f, 0f, 0f, 1920f, 1080f, false, out _, out _));
        }
    }
}

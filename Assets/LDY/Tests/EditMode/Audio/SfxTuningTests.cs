using LDY.Audio.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public class SfxTuningTests {
        [Test]
        public void CannonFire_IsQuieterAndSpacedAtHalfSecond() {
            Assert.AreEqual(0.4f, SfxTuning.VolumeScale(SfxKey.CannonFire), 1e-5f);
            Assert.AreEqual(0.5f, SfxTuning.MinInterval(SfxKey.CannonFire, 0.1f), 1e-5f);
            Assert.AreEqual(0.8f, SfxTuning.MinInterval(SfxKey.CannonFire, 0.8f), 1e-5f);
        }

        [Test]
        public void OtherKeys_AreUntouched() {
            Assert.AreEqual(1f, SfxTuning.VolumeScale(SfxKey.Jump), 1e-5f);
            Assert.AreEqual(0.05f, SfxTuning.MinInterval(SfxKey.Jump, 0.05f), 1e-5f);
            Assert.IsFalse(SfxTuning.NeedsOnScreenSource(SfxKey.Jump));
            Assert.IsTrue(SfxTuning.NeedsOnScreenSource(SfxKey.CannonFire));
        }

        [Test]
        public void ButtonPress_VoiceCountsOnlyAudiblePart() {
            Assert.AreEqual(0.4f, SfxTuning.VoiceSeconds(SfxKey.ButtonPress, 2.84f), 1e-5f);
            Assert.AreEqual(0.19f, SfxTuning.VoiceSeconds(SfxKey.ButtonPress, 0.19f), 1e-5f);
            Assert.AreEqual(2.84f, SfxTuning.VoiceSeconds(SfxKey.Jump, 2.84f), 1e-5f);

            // 밟기·떼기를 0.3초 간격으로 4번 해도 막히지 않는다(동시 수 3).
            var gate = new PlaybackGate();
            for (var i = 0; i < 4; i++)
                Assert.IsTrue(gate.TryPlay((int)SfxKey.ButtonPress, i * 0.3f, SfxTuning.VoiceSeconds(SfxKey.ButtonPress, 2.84f), 0.05f, 3), "재생 " + i);
        }

        [Test]
        public void ScreenCheck_UsesViewportWithMargin() {
            Assert.IsTrue(SfxTuning.IsOnScreen(0.5f, 0.5f, 10f, 0.05f));
            Assert.IsTrue(SfxTuning.IsOnScreen(1.04f, 0.5f, 10f, 0.05f));
            Assert.IsFalse(SfxTuning.IsOnScreen(0.5f, 1.9f, 10f, 0.05f)); // 1-4 대포는 화면 위쪽 밖
            Assert.IsFalse(SfxTuning.IsOnScreen(0.5f, 0.5f, -1f, 0.05f));
        }

        [Test]
        public void MinIntervalGate_SuppressesThreeCannonsFiringTogether() {
            var gate = new PlaybackGate();
            var interval = SfxTuning.MinInterval(SfxKey.CannonFire, 0.1f);
            Assert.IsTrue(gate.TryPlay((int)SfxKey.CannonFire, 0f, 0.3f, interval, 3));
            Assert.IsFalse(gate.TryPlay((int)SfxKey.CannonFire, 0.01f, 0.3f, interval, 3));
            Assert.IsFalse(gate.TryPlay((int)SfxKey.CannonFire, 0.4f, 0.3f, interval, 3));
            Assert.IsTrue(gate.TryPlay((int)SfxKey.CannonFire, 0.5f, 0.3f, interval, 3));
        }
    }
}

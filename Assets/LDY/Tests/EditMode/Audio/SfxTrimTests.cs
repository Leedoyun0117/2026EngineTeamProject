using LDY.Audio.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public class SfxTrimTests {
        [Test]
        public void NoTrim_KeepsWholeClip() {
            Assert.IsFalse(SfxTrim.IsTrimmed(0f, 0f));
            Assert.AreEqual(5.31f, SfxTrim.VoiceSeconds(5.31f, 0f, 0f, 0.08f), 1e-5f);
            Assert.AreEqual(1f, SfxTrim.Gain(100f, 0f, 0.08f, out var done), 1e-5f);
            Assert.IsFalse(done);
        }

        [Test]
        public void AbilityCut_VoiceIsMaxDurationPlusFade() {
            Assert.IsTrue(SfxTrim.IsTrimmed(1f, 0.4f));
            Assert.AreEqual(0.48f, SfxTrim.VoiceSeconds(5.31f, 1f, 0.4f, 0.08f), 1e-5f);

            // 0.1초 간격·동시 2: 0.5초 간격 연타는 계속 통과(파일 길이 5.3초로 세던 때는 세 번째부터 막혔다).
            var gate = new PlaybackGate();
            var voice = SfxTrim.VoiceSeconds(5.31f, 1f, 0.4f, 0.08f);
            for (var i = 0; i < 6; i++)
                Assert.IsTrue(gate.TryPlay((int)SfxKey.AbilityCut, i * 0.5f, voice, 0.1f, 2), "재생 " + i);
        }

        [Test]
        public void OffsetOnly_CountsRestOfClip() {
            Assert.AreEqual(4.31f, SfxTrim.VoiceSeconds(5.31f, 1f, 0f, 0.08f), 1e-4f);
            Assert.AreEqual(0.2f, SfxTrim.VoiceSeconds(1.2f, 1f, 0.4f, 0.08f), 1e-4f);
        }

        [Test]
        public void Offset_IsClampedInsideClip() {
            Assert.AreEqual(0f, SfxTrim.ClampOffset(-1f, 2f), 1e-5f);
            Assert.AreEqual(1.99f, SfxTrim.ClampOffset(5f, 2f), 1e-5f);
            Assert.AreEqual(0f, SfxTrim.ClampOffset(1f, 0f), 1e-5f);
        }

        [Test]
        public void Gain_FadesAfterMaxDurationThenStops() {
            Assert.AreEqual(1f, SfxTrim.Gain(0.39f, 0.4f, 0.08f, out var d0), 1e-5f);
            Assert.IsFalse(d0);
            Assert.AreEqual(0.5f, SfxTrim.Gain(0.44f, 0.4f, 0.08f, out var d1), 1e-4f);
            Assert.IsFalse(d1);
            Assert.AreEqual(0f, SfxTrim.Gain(0.48f, 0.4f, 0.08f, out var d2), 1e-5f);
            Assert.IsTrue(d2);
            SfxTrim.Gain(0.4f, 0.4f, 0f, out var d3);
            Assert.IsTrue(d3);
        }
    }
}

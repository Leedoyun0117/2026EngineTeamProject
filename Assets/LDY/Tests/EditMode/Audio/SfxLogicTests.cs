using LDY.Audio.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public class PlaybackGateTests {
        [Test]
        public void MinInterval_BlocksTooSoonRepeat() {
            var gate = new PlaybackGate();
            Assert.IsTrue(gate.TryPlay(1, 0f, 1f, 0.1f, 0));
            Assert.IsFalse(gate.TryPlay(1, 0.05f, 1f, 0.1f, 0));
            Assert.IsTrue(gate.TryPlay(1, 0.10f, 1f, 0.1f, 0));
        }

        [Test]
        public void MinInterval_IsPerKey() {
            var gate = new PlaybackGate();
            Assert.IsTrue(gate.TryPlay(1, 0f, 1f, 0.5f, 0));
            Assert.IsTrue(gate.TryPlay(2, 0.01f, 1f, 0.5f, 0));
        }

        [Test]
        public void MaxVoices_BlocksUntilOneEnds() {
            var gate = new PlaybackGate();
            Assert.IsTrue(gate.TryPlay(1, 0f, 1f, 0f, 2));
            Assert.IsTrue(gate.TryPlay(1, 0.1f, 1f, 0f, 2));
            Assert.IsFalse(gate.TryPlay(1, 0.5f, 1f, 0f, 2));
            Assert.IsTrue(gate.TryPlay(1, 1.0f, 1f, 0f, 2));
        }

        [Test]
        public void RejectedPlay_DoesNotReserveVoiceOrInterval() {
            var gate = new PlaybackGate();
            Assert.IsTrue(gate.TryPlay(1, 0f, 1f, 0.2f, 1));
            Assert.IsFalse(gate.TryPlay(1, 0.1f, 1f, 0.2f, 1));
            Assert.AreEqual(1, gate.Active(1, 0.1f));
            Assert.IsTrue(gate.TryPlay(1, 1.0f, 1f, 0.2f, 1));
        }

        [Test]
        public void ZeroLimits_MeanUnlimited() {
            var gate = new PlaybackGate();
            for (var i = 0; i < 20; i++)
                Assert.IsTrue(gate.TryPlay(1, 0f, 5f, 0f, 0));
        }

        [Test]
        public void Clear_ForgetsEverything() {
            var gate = new PlaybackGate();
            gate.TryPlay(1, 0f, 5f, 1f, 1);
            gate.Clear();
            Assert.IsTrue(gate.TryPlay(1, 0.1f, 5f, 1f, 1));
        }
    }

    public class ClipPickerTests {
        [Test]
        public void Empty_ReturnsMinusOne() => Assert.AreEqual(-1, ClipPicker.Pick(0, -1, 0.5f));

        [Test]
        public void Single_AlwaysZero() => Assert.AreEqual(0, ClipPicker.Pick(1, 0, 0.9f));

        [Test]
        public void NeverRepeatsLast_WhenMoreThanOne() {
            for (var count = 2; count <= 5; count++)
            for (var last = 0; last < count; last++)
            for (var step = 0; step <= 20; step++) {
                var pick = ClipPicker.Pick(count, last, step / 20f);
                Assert.AreNotEqual(last, pick);
                Assert.That(pick, Is.InRange(0, count - 1));
            }
        }

        [Test]
        public void NoLast_CoversWholeRange() {
            Assert.AreEqual(0, ClipPicker.Pick(3, -1, 0f));
            Assert.AreEqual(1, ClipPicker.Pick(3, -1, 0.5f));
            Assert.AreEqual(2, ClipPicker.Pick(3, -1, 0.999f));
        }

        [Test]
        public void RollOutOfRange_IsClamped() {
            Assert.That(ClipPicker.Pick(3, -1, 5f), Is.InRange(0, 2));
            Assert.That(ClipPicker.Pick(3, -1, -1f), Is.InRange(0, 2));
        }
    }

    public class FootstepTimerTests {
        [Test]
        public void FirstStepFiresImmediately_ThenByInterval() {
            var timer = new FootstepTimer();
            Assert.IsTrue(timer.Tick(0.016f, true, 0.3f));
            Assert.IsFalse(timer.Tick(0.2f, true, 0.3f));
            Assert.IsTrue(timer.Tick(0.2f, true, 0.3f));
        }

        [Test]
        public void StopResets_SoNextWalkFiresAgain() {
            var timer = new FootstepTimer();
            timer.Tick(0.016f, true, 0.3f);
            Assert.IsFalse(timer.Tick(0.1f, false, 0.3f));
            Assert.IsTrue(timer.Tick(0.016f, true, 0.3f));
        }

        [Test]
        public void NonPositiveInterval_NeverFires() {
            var timer = new FootstepTimer();
            Assert.IsFalse(timer.Tick(1f, true, 0f));
        }
    }
}

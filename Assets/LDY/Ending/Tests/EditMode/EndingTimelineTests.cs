using System;
using LDY.Ending.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public sealed class EndingTimelineTests {
        // 기다림 0, 나머지 1~8초: 시작 시각 0,0,1,3,6,10,15,21,28 / 끝 36
        private static EndingTimeline Sample() => new EndingTimeline(0f, 1f, 2f, 3f, 4f, 5f, 6f, 7f, 8f);

        [Test]
        public void Total_IsSumOfPhases() {
            Assert.AreEqual(36f, Sample().Total, 1e-4f);
        }

        [Test]
        public void Constructor_RejectsWrongCount() {
            Assert.Throws<ArgumentException>(() => new EndingTimeline(1f, 2f));
            Assert.Throws<ArgumentException>(() => new EndingTimeline(null));
        }

        [Test]
        public void NegativeOrNaNDuration_CountsAsZero() {
            var t = new EndingTimeline(-1f, float.NaN, 2f, float.PositiveInfinity, 0f, 0f, 0f, 0f, 1f);
            Assert.AreEqual(3f, t.Total, 1e-4f);
            Assert.AreEqual(EndingPhase.Restore, t.Evaluate(0f).Phase);
        }

        [Test]
        public void ZeroLengthDelay_IsSkipped() {
            Assert.AreEqual(EndingPhase.Blackout, Sample().Evaluate(0f).Phase);
        }

        [Test]
        public void Boundary_BelongsToNextPhase() {
            var t = Sample();
            Assert.AreEqual(EndingPhase.Blackout, t.Evaluate(0.999f).Phase);
            Assert.AreEqual(EndingPhase.Restore, t.Evaluate(1f).Phase);
            Assert.AreEqual(0f, t.Evaluate(1f).Local, 1e-4f);
            Assert.AreEqual(EndingPhase.FadeOut, t.Evaluate(28f).Phase);
            Assert.AreEqual(EndingPhase.FadeOut, t.Evaluate(35.999f).Phase);
            Assert.AreEqual(EndingPhase.Done, t.Evaluate(36f).Phase);
        }

        [Test]
        public void Evaluate_ProgressInsidePhase() {
            var f = Sample().Evaluate(2f); // Restore 1~3
            Assert.AreEqual(EndingPhase.Restore, f.Phase);
            Assert.AreEqual(1f, f.Local, 1e-4f);
            Assert.AreEqual(0.5f, f.Progress, 1e-4f);
        }

        [Test]
        public void Evaluate_NegativeOrNaNTime_IsStart() {
            Assert.AreEqual(EndingPhase.Blackout, Sample().Evaluate(-5f).Phase);
            Assert.AreEqual(EndingPhase.Blackout, Sample().Evaluate(float.NaN).Phase);
        }

        [Test]
        public void StartOfAndDurationOf() {
            var t = Sample();
            Assert.AreEqual(28f, t.StartOf(EndingPhase.FadeOut), 1e-4f);
            Assert.AreEqual(8f, t.DurationOf(EndingPhase.FadeOut), 1e-4f);
            Assert.AreEqual(36f, t.StartOf(EndingPhase.Done), 1e-4f);
            Assert.AreEqual(0f, t.DurationOf(EndingPhase.Done), 1e-4f);
        }

        [Test]
        public void ZeroLengthPhase_ProgressIsOne() {
            var f = new EndingFrame(EndingPhase.Reveal, 0f, 0f, 0f);
            Assert.AreEqual(1f, f.Progress);
        }
    }

    public sealed class EndingRunTests {
        private static EndingTimeline Sample() => new EndingTimeline(0f, 1f, 2f, 3f, 4f, 5f, 6f, 7f, 8f);

        [Test]
        public void Tick_AdvancesToDone() {
            var run = new EndingRun(Sample(), 0.5f, 1f);
            for (var i = 0; i < 40 && !run.Finished; i++) run.Tick(1f, false);
            Assert.IsTrue(run.Finished);
            Assert.IsFalse(run.Skipped);
            Assert.AreEqual(EndingPhase.Done, run.Frame.Phase);
        }

        [Test]
        public void Tick_ClampsLongFrames() {
            var run = new EndingRun(Sample(), 0.5f, 0.1f);
            run.Tick(10f, false);
            Assert.AreEqual(0.1f, run.Time, 1e-4f);
            run.Tick(-3f, false);
            Assert.AreEqual(0.1f, run.Time, 1e-4f);
        }

        [Test]
        public void Tick_AfterFinished_DoesNothing() {
            var run = new EndingRun(new EndingTimeline(0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0.1f), 0.5f, 1f);
            run.Tick(1f, false);
            Assert.IsTrue(run.Finished);
            var time = run.Time;
            run.Tick(1f, true);
            Assert.AreEqual(time, run.Time);
            Assert.IsFalse(run.Skipped);
        }

        [Test]
        public void HeldSkip_JumpsToFadeOut() {
            var run = new EndingRun(Sample(), 0.5f, 1f);
            run.Tick(0.1f, false); // 무장
            run.Tick(0.3f, true);
            Assert.IsFalse(run.Skipped);
            run.Tick(0.3f, true);
            Assert.IsTrue(run.Skipped);
            Assert.AreEqual(EndingPhase.FadeOut, run.Frame.Phase);
            Assert.AreEqual(0f, run.Frame.Local, 1e-4f);
        }

        [Test]
        public void SkipHeldFromStart_IsIgnoredUntilReleased() {
            var run = new EndingRun(Sample(), 0.5f, 1f);
            for (var i = 0; i < 10; i++) run.Tick(0.1f, true);
            Assert.IsFalse(run.Skipped);
            Assert.AreEqual(1f, run.Time, 1e-4f);
        }

        [Test]
        public void ShortTaps_DoNotSkip() {
            var run = new EndingRun(Sample(), 0.5f, 1f);
            run.Tick(0.1f, false);
            for (var i = 0; i < 5; i++) {
                run.Tick(0.4f, true);
                run.Tick(0.1f, false);
            }

            Assert.IsFalse(run.Skipped);
        }

        [Test]
        public void Skip_DuringFadeOut_IsNotAllowed() {
            var run = new EndingRun(Sample(), 0.5f, 100f);
            run.Tick(29f, false); // FadeOut 안
            Assert.AreEqual(EndingPhase.FadeOut, run.Frame.Phase);
            Assert.IsFalse(run.CanSkip);
            run.Tick(0.6f, true);
            Assert.IsFalse(run.Skipped);
            Assert.AreEqual(29.6f, run.Time, 1e-3f);
        }

        [Test]
        public void SkippedRun_FinishesAfterFadeOut() {
            var run = new EndingRun(Sample(), 0.5f, 1f);
            run.Tick(0.1f, false);
            run.Tick(0.5f, true);
            Assert.IsTrue(run.Skipped);
            for (var i = 0; i < 8; i++) run.Tick(1f, false);
            Assert.IsTrue(run.Finished);
        }
    }

    public sealed class SkipHoldTests {
        [Test]
        public void TriggersOnceAtThreshold() {
            var hold = new SkipHold(0.5f, true);
            Assert.IsFalse(hold.Tick(0.25f, true));
            Assert.AreEqual(0.5f, hold.Progress, 1e-4f);
            Assert.IsTrue(hold.Tick(0.25f, true));
            Assert.IsFalse(hold.Tick(0.25f, true));
            Assert.AreEqual(1f, hold.Progress);
        }

        [Test]
        public void ReleaseResets() {
            var hold = new SkipHold(0.5f, true);
            hold.Tick(0.4f, true);
            hold.Tick(0.1f, false);
            Assert.AreEqual(0f, hold.Held);
            Assert.IsFalse(hold.Tick(0.4f, true));
        }

        [Test]
        public void NotArmed_IgnoresPressUntilReleased() {
            var hold = new SkipHold(0.5f);
            Assert.IsFalse(hold.Tick(1f, true));
            Assert.IsFalse(hold.Armed);
            hold.Tick(0f, false);
            Assert.IsTrue(hold.Armed);
            Assert.IsTrue(hold.Tick(0.5f, true));
        }

        [Test]
        public void ZeroHold_TriggersOnFirstArmedPress() {
            var hold = new SkipHold(0f, true);
            Assert.IsTrue(hold.Tick(0f, true));
        }
    }

    public sealed class EndingLookTests {
        private static EndingTimeline Sample() => new EndingTimeline(0f, 1f, 2f, 3f, 4f, 5f, 6f, 7f, 8f);

        [Test]
        public void Backdrop_And_Curtain() {
            var t = Sample();
            Assert.AreEqual(0.5f, EndingLook.BackdropAlpha(t.Evaluate(0.5f)), 1e-4f);
            Assert.AreEqual(1f, EndingLook.BackdropAlpha(t.Evaluate(5f)));
            Assert.AreEqual(0f, EndingLook.CurtainAlpha(t.Evaluate(27f)));
            Assert.AreEqual(0.5f, EndingLook.CurtainAlpha(t.Evaluate(32f)), 1e-4f);
            Assert.AreEqual(1f, EndingLook.CurtainAlpha(t.Evaluate(40f)));
        }

        [Test]
        public void Bar_FillsBeforeRestoreEnds_AndStaysFull() {
            var t = Sample(); // Restore 1~3
            Assert.AreEqual(0f, EndingLook.BarProgress(t.Evaluate(0.5f)));
            Assert.AreEqual(100, EndingLook.Percent(t.Evaluate(1f + 2f * EndingLook.BarFillFraction)));
            Assert.AreEqual(1f, EndingLook.BarProgress(t.Evaluate(2.99f)));
            Assert.AreEqual(1f, EndingLook.BarProgress(t.Evaluate(4f)));
            Assert.Less(EndingLook.Percent(t.Evaluate(1.5f)), 100);
        }

        [Test]
        public void Window_OpensDuringRestore_ClosesAfter() {
            var t = Sample();
            Assert.AreEqual(0f, EndingLook.WindowOpen(t.Evaluate(0.5f)));
            Assert.AreEqual(1f, EndingLook.WindowOpen(t.Evaluate(2f)));
            Assert.AreEqual(0.5f, EndingLook.WindowOpen(t.Evaluate(4.5f)), 1e-4f); // WindowClose 3~6
            Assert.AreEqual(0f, EndingLook.WindowOpen(t.Evaluate(7f)));
        }

        [Test]
        public void Icons_StartInOrder_AndAllArrive() {
            var t = Sample();
            var early = t.Evaluate(1.3f);
            Assert.Greater(EndingLook.IconTravel(early, 0, 5, 0.6f), EndingLook.IconTravel(early, 4, 5, 0.6f));
            var full = t.Evaluate(2.9f);
            for (var i = 0; i < 5; i++) Assert.AreEqual(1f, EndingLook.IconTravel(full, i, 5, 0.6f), 1e-4f);
            Assert.AreEqual(0f, EndingLook.IconTravel(t.Evaluate(0.5f), 0, 5, 0.6f));
            Assert.AreEqual(0f, EndingLook.IconTravel(full, 0, 0, 0.6f));
        }

        [Test]
        public void IconCount_ClampsToMax() {
            Assert.AreEqual(0, EndingLook.IconCount(-3, 15));
            Assert.AreEqual(7, EndingLook.IconCount(7, 15));
            Assert.AreEqual(15, EndingLook.IconCount(22, 15));
            Assert.AreEqual(0, EndingLook.IconCount(5, -1));
        }

        [Test]
        public void TypedCount_Boundaries() {
            Assert.AreEqual(0, EndingLook.TypedCount(0f, 10f, 5));
            Assert.AreEqual(2, EndingLook.TypedCount(0.25f, 10f, 5));
            Assert.AreEqual(5, EndingLook.TypedCount(99f, 10f, 5));
            Assert.AreEqual(5, EndingLook.TypedCount(0f, 0f, 5));
            Assert.AreEqual(0, EndingLook.TypedCount(1f, 10f, 0));
        }

        [Test]
        public void Line_OnlyInItsPhase_FadesAtEnd() {
            var t = Sample(); // Line1 10~15
            EndingLook.Line(t.Evaluate(9f), EndingPhase.Line1, 10, 10f, 0.5f, true, out var v, out var a);
            Assert.AreEqual(0, v);
            Assert.AreEqual(0f, a);
            EndingLook.Line(t.Evaluate(10.5f), EndingPhase.Line1, 10, 10f, 0.5f, true, out v, out a);
            Assert.AreEqual(5, v);
            Assert.AreEqual(1f, a);
            EndingLook.Line(t.Evaluate(14.75f), EndingPhase.Line1, 10, 10f, 0.5f, true, out v, out a);
            Assert.AreEqual(10, v);
            Assert.AreEqual(0.5f, a, 1e-3f);
        }

        [Test]
        public void LastLine_StaysThroughFadeOut() {
            var t = Sample(); // Pointer 21~28, FadeOut 28~36
            EndingLook.Line(t.Evaluate(27.9f), EndingPhase.Pointer, 4, 10f, 0.5f, false, out var v, out var a);
            Assert.AreEqual(4, v);
            Assert.AreEqual(1f, a);
            EndingLook.Line(t.Evaluate(30f), EndingPhase.Pointer, 4, 10f, 0.5f, false, out v, out a);
            Assert.AreEqual(4, v);
            Assert.AreEqual(1f, a);
        }

        [Test]
        public void Character_And_Pointer_HandOff() {
            var t = Sample(); // Reveal 6~10, Pointer 21~28
            Assert.AreEqual(0f, EndingLook.CharacterLight(t.Evaluate(4f)));
            Assert.AreEqual(0.5f, EndingLook.CharacterLight(t.Evaluate(8f)), 1e-4f);
            Assert.AreEqual(1f, EndingLook.CharacterAlpha(t.Evaluate(12f)));
            Assert.AreEqual(0f, EndingLook.PointerAlpha(t.Evaluate(12f)));
            Assert.AreEqual(0f, EndingLook.CharacterAlpha(t.Evaluate(21f + EndingLook.PointerHandoffSeconds)));
            Assert.AreEqual(1f, EndingLook.PointerAlpha(t.Evaluate(21f + EndingLook.PointerHandoffSeconds)));
            Assert.Less(EndingLook.Sparkle(t.Evaluate(12f)), 0f);
        }

        [Test]
        public void EdgePoints_LieOnRectangle() {
            const int count = 15;
            for (var i = 0; i < count; i++) {
                EndingLook.EdgePoint(i, count, 300f, 160f, out var x, out var y);
                var onVertical = Math.Abs(Math.Abs(x) - 300f) < 1e-3f && Math.Abs(y) <= 160.001f;
                var onHorizontal = Math.Abs(Math.Abs(y) - 160f) < 1e-3f && Math.Abs(x) <= 300.001f;
                Assert.IsTrue(onVertical || onHorizontal, $"{i}: ({x}, {y})");
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using LDY.Ending.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public sealed class CreditsTimelineTests {
        // 기다림 0, 암전 1, 스크롤 10, 끝 대기 2, 암전 1.5: 시작 0,0,1,11,13 / 끝 14.5
        private static CreditsTimeline Sample() => new CreditsTimeline(0f, 1f, 10f, 2f, 1.5f);

        [Test]
        public void Total_IsSumOfPhases() => Assert.AreEqual(14.5f, Sample().Total, 1e-4f);

        [Test]
        public void ZeroLengthDelay_IsSkipped() => Assert.AreEqual(CreditsPhase.Blackout, Sample().Evaluate(0f).Phase);

        [Test]
        public void NegativeOrNaNDuration_CountsAsZero() {
            var t = new CreditsTimeline(-1f, float.NaN, 3f, float.PositiveInfinity, 1f);
            Assert.AreEqual(4f, t.Total, 1e-4f);
            Assert.AreEqual(CreditsPhase.Scroll, t.Evaluate(0f).Phase);
        }

        [Test]
        public void EndHold_Boundaries() {
            var t = Sample();
            Assert.AreEqual(CreditsPhase.Scroll, t.Evaluate(10.999f).Phase);
            Assert.AreEqual(CreditsPhase.Hold, t.Evaluate(11f).Phase);
            Assert.AreEqual(CreditsPhase.Hold, t.Evaluate(12.999f).Phase);
            Assert.AreEqual(CreditsPhase.FadeOut, t.Evaluate(13f).Phase);
            Assert.AreEqual(CreditsPhase.Done, t.Evaluate(14.5f).Phase);
        }

        [Test]
        public void ZeroEndHold_GoesStraightToFadeOut() {
            var t = new CreditsTimeline(0f, 1f, 10f, 0f, 1.5f);
            Assert.AreEqual(CreditsPhase.FadeOut, t.Evaluate(11f).Phase);
        }

        [Test]
        public void Evaluate_NegativeOrNaNTime_IsStart() {
            Assert.AreEqual(CreditsPhase.Blackout, Sample().Evaluate(-5f).Phase);
            Assert.AreEqual(CreditsPhase.Blackout, Sample().Evaluate(float.NaN).Phase);
        }
    }

    public sealed class CreditsRunTests {
        private static CreditsTimeline Sample() => new CreditsTimeline(0f, 1f, 10f, 2f, 1.5f);

        [Test]
        public void Tick_AdvancesToDone_WithoutSkip() {
            var run = new CreditsRun(Sample(), 0.5f, 1f);
            for (var i = 0; i < 30 && !run.Finished; i++) run.Tick(1f, false);
            Assert.IsTrue(run.Finished);
            Assert.IsFalse(run.Skipped);
        }

        [Test]
        public void Tick_ClampsLongFrames() {
            var run = new CreditsRun(Sample(), 0.5f, 0.1f);
            run.Tick(10f, false);
            Assert.AreEqual(0.1f, run.Time, 1e-4f);
            run.Tick(-3f, false);
            Assert.AreEqual(0.1f, run.Time, 1e-4f);
        }

        [Test]
        public void HeldSkip_JumpsToFadeOut() {
            var run = new CreditsRun(Sample(), 0.5f, 1f);
            run.Tick(0.1f, false); // 무장
            run.Tick(0.3f, true);
            Assert.IsFalse(run.Skipped);
            run.Tick(0.3f, true);
            Assert.IsTrue(run.Skipped);
            Assert.AreEqual(CreditsPhase.FadeOut, run.Frame.Phase);
            Assert.AreEqual(0f, run.Frame.Local, 1e-4f);
        }

        [Test]
        public void SkipDuringEndHold_StillWorks() {
            var run = new CreditsRun(Sample(), 0.5f, 100f);
            run.Tick(11.5f, false);
            Assert.AreEqual(CreditsPhase.Hold, run.Frame.Phase);
            run.Tick(0.5f, true);
            Assert.IsTrue(run.Skipped);
            Assert.AreEqual(CreditsPhase.FadeOut, run.Frame.Phase);
        }

        [Test]
        public void SkipHeldFromStart_IsIgnoredUntilReleased() {
            var run = new CreditsRun(Sample(), 0.5f, 1f);
            for (var i = 0; i < 10; i++) run.Tick(0.1f, true);
            Assert.IsFalse(run.Skipped);
        }

        [Test]
        public void ShortTaps_DoNotSkip() {
            var run = new CreditsRun(Sample(), 0.5f, 1f);
            run.Tick(0.1f, false);
            for (var i = 0; i < 5; i++) {
                run.Tick(0.4f, true);
                run.Tick(0.1f, false);
            }

            Assert.IsFalse(run.Skipped);
        }

        [Test]
        public void Skip_DuringFadeOut_IsNotAllowed() {
            var run = new CreditsRun(Sample(), 0.5f, 100f);
            run.Tick(13.5f, false);
            Assert.IsFalse(run.CanSkip);
            run.Tick(0.6f, true);
            Assert.IsFalse(run.Skipped);
            Assert.AreEqual(14.1f, run.Time, 1e-3f);
        }

        [Test]
        public void Tick_AfterFinished_DoesNothing() {
            var run = new CreditsRun(new CreditsTimeline(0f, 0f, 0f, 0f, 0.1f), 0.5f, 1f);
            run.Tick(1f, false);
            Assert.IsTrue(run.Finished);
            var time = run.Time;
            run.Tick(1f, true);
            Assert.AreEqual(time, run.Time);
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
            hold.Tick(0f, false);
            Assert.IsTrue(hold.Tick(0.5f, true));
        }
    }

    public sealed class CreditsLookTests {
        private static CreditsTimeline Sample() => new CreditsTimeline(0f, 1f, 10f, 2f, 1.5f);

        [Test]
        public void Scroll_IsLinear_ThenHeldAtEnd() {
            var t = Sample();
            Assert.AreEqual(0f, CreditsLook.ScrollOffset(t.Evaluate(0.5f), 400f));
            Assert.AreEqual(200f, CreditsLook.ScrollOffset(t.Evaluate(6f), 400f), 1e-3f);
            Assert.AreEqual(400f, CreditsLook.ScrollOffset(t.Evaluate(12f), 400f));
            Assert.AreEqual(400f, CreditsLook.ScrollOffset(t.Evaluate(14f), 400f));
            Assert.AreEqual(0f, CreditsLook.ScrollOffset(t.Evaluate(6f), 0f));
        }

        [Test]
        public void ScrollSeconds_FromSpeed() {
            Assert.AreEqual(25f, CreditsLook.ScrollSeconds(450f, 18f), 1e-4f);
            Assert.AreEqual(0f, CreditsLook.ScrollSeconds(450f, 0f));
            Assert.AreEqual(0f, CreditsLook.ScrollSeconds(-1f, 18f));
        }

        [Test]
        public void Backdrop_Window_Curtain() {
            var t = Sample();
            Assert.AreEqual(0.5f, CreditsLook.BackdropAlpha(t.Evaluate(0.5f)), 1e-4f);
            Assert.IsFalse(CreditsLook.WindowVisible(t.Evaluate(0.5f)));
            Assert.IsTrue(CreditsLook.WindowVisible(t.Evaluate(1f)));
            Assert.AreEqual(0f, CreditsLook.CurtainAlpha(t.Evaluate(12f)));
            Assert.AreEqual(0.5f, CreditsLook.CurtainAlpha(t.Evaluate(13.75f)), 1e-4f);
            Assert.AreEqual(1f, CreditsLook.CurtainAlpha(t.Evaluate(20f)));
        }
    }

    public sealed class CreditsContentTests {
        private static CreditBlock Block(string role, params string[] lines) => new CreditBlock(role, lines);

        [Test]
        public void Build_Order_TitleTeamExtraThanks() {
            var lines = CreditsContent.Build("Cursor", new[] { Block("기획", "A", "B") },
                new[] { Block("배경음악", "Music", "URL") }, "Thanks");
            CollectionAssert.AreEqual(
                new[] { "Cursor", "기획", "A", "B", "배경음악", "Music", "URL", "Thanks" },
                lines.Select(l => l.Text).ToArray());
            Assert.AreEqual(CreditLineKind.Title, lines[0].Kind);
            Assert.AreEqual(CreditLineKind.Role, lines[1].Kind);
            Assert.AreEqual(CreditLineKind.Name, lines[2].Kind);
            Assert.AreEqual(CreditLineKind.Thanks, lines[7].Kind);
        }

        [Test]
        public void Build_SkipsBlankRolesAndNames() {
            var lines = CreditsContent.Build("", new[] { Block("", "", " "), Block("아트", null, "C"), null },
                new[] { new CreditBlock("빈 줄", null) }, null);
            CollectionAssert.AreEqual(new[] { "아트", "C", "빈 줄" }, lines.Select(l => l.Text).ToArray());
        }

        [Test]
        public void EmptyCreditData_WithExtras_StillHasBody() {
            var lines = CreditsContent.Build("Cursor", new CreditBlock[0], new[] { Block("배경음악", "Music") }, "Thanks");
            Assert.IsTrue(CreditsContent.HasBody(lines));
        }

        [Test]
        public void EmptyCreditData_AndNoExtras_FallsBack() {
            var lines = CreditsContent.Build("Cursor", null, new CreditBlock[0], "Thanks");
            Assert.IsFalse(CreditsContent.HasBody(lines)); // 제목·마지막 줄만 있으면 크레딧을 띄우지 않는다
            Assert.IsFalse(CreditsContent.HasBody(null));
        }
    }

    public sealed class CreditsLayoutTests {
        private static List<CreditLine> Lines(params CreditLineKind[] kinds) =>
            kinds.Select((k, i) => new CreditLine(k, "L" + i)).ToList();

        [Test]
        public void Tops_FollowHeightsAndGaps() {
            var lines = Lines(CreditLineKind.Title, CreditLineKind.Role, CreditLineKind.Name, CreditLineKind.Name,
                CreditLineKind.Role, CreditLineKind.Name, CreditLineKind.Thanks);
            var heights = new float[] { 24, 12, 12, 12, 12, 12, 14 };
            var layout = new CreditsLayout(lines, heights, 200f);
            Assert.AreEqual(0f, layout.TopOf(0));
            Assert.AreEqual(24f + CreditsLayout.TitleGap, layout.TopOf(1));
            Assert.AreEqual(layout.TopOf(1) + 12f + CreditsLayout.NameGap, layout.TopOf(2));
            Assert.AreEqual(layout.TopOf(2) + 12f, layout.TopOf(3));
            Assert.AreEqual(layout.TopOf(3) + 12f + CreditsLayout.RoleGap, layout.TopOf(4));
            Assert.AreEqual(layout.TopOf(5) + 12f + CreditsLayout.ThanksGap, layout.TopOf(6));
            Assert.AreEqual(layout.TopOf(6) + 14f, layout.ContentHeight);
        }

        [Test]
        public void ScrollDistance_EndsWithLastLineCentered() {
            var lines = Lines(CreditLineKind.Title, CreditLineKind.Role, CreditLineKind.Name, CreditLineKind.Thanks);
            var heights = new float[] { 24, 12, 12, 14 };
            var layout = new CreditsLayout(lines, heights, 200f);
            // 끝: 마지막 줄 가운데(내용 위에서 ContentHeight - 7) = 보기 영역 가운데(바닥에서 100)
            Assert.AreEqual(100f + layout.ContentHeight - 7f, layout.ScrollDistance, 1e-4f);
            var lastCenterFromBottom = layout.ScrollDistance - (layout.TopOf(3) + 7f);
            Assert.AreEqual(100f, lastCenterFromBottom, 1e-4f);
        }

        [Test]
        public void ManyLines_GrowDistance_NotClipped() {
            var few = Lines(Enumerable.Repeat(CreditLineKind.Name, 10).ToArray());
            var many = Lines(Enumerable.Repeat(CreditLineKind.Name, 200).ToArray());
            var a = new CreditsLayout(few, Enumerable.Repeat(12f, 10).ToList(), 264f);
            var b = new CreditsLayout(many, Enumerable.Repeat(12f, 200).ToList(), 264f);
            Assert.AreEqual(2400f, b.ContentHeight, 1e-3f);
            Assert.Greater(b.ScrollDistance, a.ScrollDistance);
            // 첫 줄은 처음에 보기 영역 아래(안 보임)에서 출발하고, 마지막 줄은 끝에서 반드시 보기 영역 안에 있다.
            var lastTopFromBottom = b.ScrollDistance - b.TopOf(199);
            Assert.That(lastTopFromBottom, Is.InRange(0f, 264f));
        }

        [Test]
        public void Empty_HasZeroDistance() {
            var layout = new CreditsLayout(new List<CreditLine>(), new List<float>(), 264f);
            Assert.AreEqual(0, layout.Count);
            Assert.AreEqual(0f, layout.ScrollDistance);
        }

        [Test]
        public void NullArguments_Throw() {
            Assert.Throws<ArgumentNullException>(() => new CreditsLayout(null, new float[0], 1f));
            Assert.Throws<ArgumentNullException>(() => new CreditsRun(null, 0.5f));
        }
    }
}

using LDY.KeyGuide.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public class KeyGuidePagerTests {
        [Test]
        public void StartsOnFirstPageWithCloseLocked() {
            var pager = new KeyGuidePager(3);
            Assert.AreEqual(0, pager.Index);
            Assert.IsTrue(pager.IsFirst);
            Assert.IsFalse(pager.IsLast);
            Assert.IsFalse(pager.ReachedEnd);
            Assert.IsFalse(pager.CanClose);
            Assert.IsFalse(pager.CanCancel);
        }

        [Test]
        public void PreviousOnFirstPageIsIgnored() {
            var pager = new KeyGuidePager(3);
            Assert.IsFalse(pager.Move(-1));
            Assert.AreEqual(0, pager.Index);
            Assert.IsFalse(pager.CanGoPrevious);
        }

        [Test]
        public void NextOnLastPageIsIgnored() {
            var pager = new KeyGuidePager(3);
            pager.Move(1);
            pager.Move(1);
            Assert.IsTrue(pager.IsLast);
            Assert.IsFalse(pager.Move(1));
            Assert.AreEqual(2, pager.Index);
            Assert.IsFalse(pager.CanGoNext);
        }

        [Test]
        public void CloseUnlocksOnlyWhenLastPageIsReached() {
            var pager = new KeyGuidePager(3);
            Assert.IsTrue(pager.Move(1));
            Assert.IsFalse(pager.CanClose);
            Assert.IsTrue(pager.Move(1));
            Assert.IsTrue(pager.ReachedEnd);
            Assert.IsTrue(pager.CanClose);
        }

        [Test]
        public void ReachedEndStaysAfterGoingBack() {
            var pager = new KeyGuidePager(3);
            pager.Move(1);
            pager.Move(1);
            pager.Move(-1);
            Assert.AreEqual(1, pager.Index);
            Assert.IsTrue(pager.ReachedEnd);
            Assert.IsTrue(pager.CanClose);
        }

        [Test]
        public void ZeroDirectionDoesNothing() {
            var pager = new KeyGuidePager(3);
            Assert.IsFalse(pager.Move(0));
            Assert.AreEqual(0, pager.Index);
        }

        [Test]
        public void SinglePageCanCloseImmediately() {
            var pager = new KeyGuidePager(1);
            Assert.IsTrue(pager.IsFirst);
            Assert.IsTrue(pager.IsLast);
            Assert.IsTrue(pager.CanClose);
            Assert.IsFalse(pager.Move(1));
            Assert.IsFalse(pager.Move(-1));
        }

        [Test]
        public void EmptyGuideIsNotATrap() {
            var pager = new KeyGuidePager(0);
            Assert.IsTrue(pager.CanClose);
            Assert.IsFalse(pager.Move(1));
        }

        [Test]
        public void ReviewAllowsCancelOnAnyPageButCloseStillNeedsEnd() {
            var pager = new KeyGuidePager(3);
            pager.Reset(KeyGuideOpenMode.Review);
            Assert.IsTrue(pager.CanCancel);
            Assert.IsFalse(pager.CanClose);
            pager.Move(1);
            Assert.IsTrue(pager.CanCancel);
        }

        [Test]
        public void ResetGoesBackToStartAndClearsReachedEnd() {
            var pager = new KeyGuidePager(2);
            pager.Move(1);
            Assert.IsTrue(pager.ReachedEnd);
            pager.Reset(KeyGuideOpenMode.FirstRun);
            Assert.AreEqual(0, pager.Index);
            Assert.IsFalse(pager.ReachedEnd);
            Assert.IsFalse(pager.CanCancel);
        }
    }

    public class KeyGuideArrowRuleTests {
        [Test]
        public void PreviousDisabledOnFirstPageNextDisabledOnLast() {
            var pager = new KeyGuidePager(3);
            Assert.IsFalse(KeyGuideArrowRule.PreviousEnabled(pager));
            Assert.IsTrue(KeyGuideArrowRule.NextEnabled(pager));
            pager.Move(1);
            pager.Move(1);
            Assert.IsTrue(KeyGuideArrowRule.PreviousEnabled(pager));
            Assert.IsFalse(KeyGuideArrowRule.NextEnabled(pager));
        }

        [Test]
        public void DisabledWinsOverPressed() {
            Assert.AreEqual(KeyGuideArrowState.Disabled, KeyGuideArrowRule.StateOf(false, true));
            Assert.AreEqual(KeyGuideArrowState.Pressed, KeyGuideArrowRule.StateOf(true, true));
            Assert.AreEqual(KeyGuideArrowState.Normal, KeyGuideArrowRule.StateOf(true, false));
        }

        [Test]
        public void NextBlinksUntilEndThenCloseIsHighlighted() {
            var pager = new KeyGuidePager(2);
            Assert.IsTrue(KeyGuideArrowRule.NextBlinks(pager));
            Assert.IsFalse(KeyGuideArrowRule.CloseHighlighted(pager));
            pager.Move(1);
            Assert.IsFalse(KeyGuideArrowRule.NextBlinks(pager));
            Assert.IsTrue(KeyGuideArrowRule.CloseHighlighted(pager));
        }

        [Test]
        public void AfterReachingEndGoingBackStopsBlinkAndHighlight() {
            var pager = new KeyGuidePager(3);
            pager.Move(1);
            pager.Move(1);
            pager.Move(-1);
            Assert.IsFalse(KeyGuideArrowRule.NextBlinks(pager));
            Assert.IsFalse(KeyGuideArrowRule.CloseHighlighted(pager));
        }
    }

    public class KeyGuideTimingTests {
        [Test]
        public void BlinkStaysBetweenMinAndOne() {
            Assert.AreEqual(1f, KeyGuideBlink.Alpha(0.0, 1f, 0.6f), 1e-4f);
            Assert.AreEqual(0.6f, KeyGuideBlink.Alpha(0.5, 1f, 0.6f), 1e-4f);
            Assert.AreEqual(1f, KeyGuideBlink.Alpha(1.0, 1f, 0.6f), 1e-4f);
            for (var t = 0.0; t < 3.0; t += 0.07) {
                var alpha = KeyGuideBlink.Alpha(t, 1f, 0.6f);
                Assert.GreaterOrEqual(alpha, 0.6f - 1e-4f);
                Assert.LessOrEqual(alpha, 1f + 1e-4f);
            }
        }

        [Test]
        public void ZeroPeriodMeansNoBlink() {
            Assert.AreEqual(1f, KeyGuideBlink.Alpha(0.3, 0f, 0.6f));
        }

        [Test]
        public void PressFlashLastsForGivenSeconds() {
            var flash = new KeyGuidePressFlash();
            Assert.IsFalse(flash.IsOn(10.0));
            flash.Trigger(10.0, 0.1f);
            Assert.IsTrue(flash.IsOn(10.05));
            Assert.IsFalse(flash.IsOn(10.11));
            flash.Trigger(11.0, 0.1f);
            flash.Clear();
            Assert.IsFalse(flash.IsOn(11.0));
        }

        [Test]
        public void DotsMarkCurrentPage() {
            Assert.AreEqual("○ ● ○", KeyGuideDots.Build(3, 1, "●", "○"));
            Assert.AreEqual("", KeyGuideDots.Build(0, 0, "●", "○"));
        }
    }
}

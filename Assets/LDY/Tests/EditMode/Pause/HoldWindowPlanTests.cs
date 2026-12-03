using LDY.Pause.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public class HoldWindowPlanTests {
        [Test]
        public void StaysClosedDuringTheShowDelay() {
            var plan = new HoldWindowPlan();
            Assert.AreEqual(HoldWindowAction.None, plan.Next(true, 0.05f, 0.1f));
            Assert.AreEqual(HoldWindowAction.None, plan.Next(true, 0.09f, 0.1f));
            Assert.IsFalse(plan.IsOpen);
        }

        [Test]
        public void OpensOnceThenUpdates() {
            var plan = new HoldWindowPlan();
            Assert.AreEqual(HoldWindowAction.Open, plan.Next(true, 0.12f, 0.1f));
            Assert.AreEqual(HoldWindowAction.Update, plan.Next(true, 0.2f, 0.1f));
            Assert.IsTrue(plan.IsOpen);
        }

        [Test]
        public void ReleasingAfterOpenClosesOnce() {
            var plan = new HoldWindowPlan();
            plan.Next(true, 0.2f, 0.1f);
            Assert.AreEqual(HoldWindowAction.Close, plan.Next(false, 0f, 0.1f));
            Assert.AreEqual(HoldWindowAction.None, plan.Next(false, 0f, 0.1f));
        }

        [Test]
        public void ShortTapNeverOpensOrCloses() {
            var plan = new HoldWindowPlan();
            plan.Next(true, 0.05f, 0.1f);
            Assert.AreEqual(HoldWindowAction.None, plan.Next(false, 0f, 0.1f));
        }

        [Test]
        public void ReleaseHandsTheWindowOverWithoutClosing() {
            var plan = new HoldWindowPlan();
            plan.Next(true, 0.3f, 0.1f);
            plan.Release();
            Assert.IsFalse(plan.IsOpen);
            Assert.AreEqual(HoldWindowAction.None, plan.Next(true, 0f, 0.1f));
        }

        [Test]
        public void ZeroDelayOpensOnTheFirstHeldFrame() {
            var plan = new HoldWindowPlan();
            Assert.AreEqual(HoldWindowAction.Open, plan.Next(true, 0.016f, 0f));
        }
    }
}

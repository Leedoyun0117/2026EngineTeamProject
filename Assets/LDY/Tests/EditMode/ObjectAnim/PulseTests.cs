using System.Linq;
using LDY.ObjectAnim;
using NUnit.Framework;

namespace LDY.Tests {
    public sealed class PulseTimerTests {
        [Test]
        public void StartsOff() => Assert.IsFalse(new PulseTimer(0.3f).IsOn);

        [Test]
        public void TriggerTurnsOnThenOffAfterDuration() {
            var t = new PulseTimer(0.3f);
            Assert.AreEqual(PulseChange.TurnedOn, t.Trigger());
            Assert.AreEqual(PulseChange.None, t.Tick(0.2f));
            Assert.IsTrue(t.IsOn);
            Assert.AreEqual(PulseChange.TurnedOff, t.Tick(0.11f));
            Assert.IsFalse(t.IsOn);
        }

        [Test]
        public void TriggerWhileOnRefillsTimeWithoutChange() {
            var t = new PulseTimer(0.3f);
            t.Trigger();
            t.Tick(0.25f);
            Assert.AreEqual(PulseChange.None, t.Trigger());
            Assert.AreEqual(PulseChange.None, t.Tick(0.25f));
            Assert.AreEqual(PulseChange.TurnedOff, t.Tick(0.06f));
        }

        [Test]
        public void TickWhileOffDoesNothing() => Assert.AreEqual(PulseChange.None, new PulseTimer(0.3f).Tick(5f));

        [Test]
        public void NonPositiveDurationFallsBackToDefault() => Assert.AreEqual(0.3f, new PulseTimer(0f).Duration, 1e-6f);
    }

    public sealed class PulseRuleTests {
        [TestCase("HES.Script.Object.For2_2.Switch")]
        [TestCase("HES.Script.Object.For2_1.Switch")]
        public void EventLeversHavePulseRules(string type) {
            Assert.IsTrue(ObjectAnimRules.TryMatch(type, "w2.lever", out var rule));
            Assert.IsTrue(rule.IsPulse);
            Assert.IsFalse(rule.IsToggle);
            Assert.AreEqual(0.3f, rule.PulseSeconds, 1e-6f);
            Assert.AreEqual(ObjectAnimRules.PlayerTag, rule.TriggerTag, "HES 코드가 Player 태그만 받는다");
            Assert.AreEqual("off", rule.ToggleClip(false).Name);
            Assert.AreEqual("on", rule.ToggleClip(true).Name);
        }

        [Test]
        public void StatefulHesSwitchStillUsesToggleRule() {
            Assert.IsTrue(ObjectAnimRules.TryMatch(ObjectAnimRules.SwitchType, "w2.lever", out var rule));
            Assert.IsTrue(rule.IsToggle);
        }

        [Test]
        public void PulseRulesNeedBothClipsAndHaveUniqueIds() {
            foreach (var rule in ObjectAnimRules.All.Where(r => r.IsPulse)) {
                Assert.IsFalse(rule.Idle.IsEmpty, rule.Id);
                Assert.IsFalse(rule.Pressed.IsEmpty, rule.Id);
            }

            Assert.AreEqual(ObjectAnimRules.All.Count, ObjectAnimRules.All.Select(r => r.Id).Distinct().Count());
        }
    }
}

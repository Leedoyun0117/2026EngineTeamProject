using System.Linq;
using LDY.ObjectAnim;
using NUnit.Framework;

namespace LDY.Tests {
    public class LeverTrackerTests {
        [Test]
        public void ReflectionFollowsReadValue() {
            var t = new LeverTracker(true);
            Assert.AreEqual(LeverSource.Reflection, t.Source);
            Assert.AreEqual(LeverChange.None, t.Observe(false));
            Assert.AreEqual(LeverChange.TurnedOn, t.Observe(true));
            Assert.IsTrue(t.IsOn);
            Assert.AreEqual(LeverChange.None, t.Observe(true));
            Assert.AreEqual(LeverChange.TurnedOff, t.Observe(false));
        }

        [Test]
        public void ReflectionIgnoresTriggerEntries() {
            var t = new LeverTracker(true);
            Assert.AreEqual(LeverChange.None, t.Entered());
            Assert.IsFalse(t.IsOn);
        }

        [Test]
        public void ReflectionStartsFromInitialRead() {
            var t = new LeverTracker(true, true);
            Assert.IsTrue(t.IsOn);
            Assert.AreEqual(LeverChange.None, t.Observe(true));
        }

        [Test]
        public void MirrorTogglesOnEveryEntry() {
            var t = new LeverTracker(false);
            Assert.AreEqual(LeverSource.Mirror, t.Source);
            Assert.AreEqual(LeverChange.TurnedOn, t.Entered());
            Assert.AreEqual(LeverChange.TurnedOff, t.Entered());
            Assert.IsFalse(t.IsOn);
        }

        [Test]
        public void MirrorIgnoresReadValues() {
            var t = new LeverTracker(false);
            Assert.AreEqual(LeverChange.None, t.Observe(true));
            Assert.IsFalse(t.IsOn);
        }

        [Test]
        public void FallbackKeepsStateAndSwitchesToMirror() {
            var t = new LeverTracker(true);
            t.Observe(true);
            t.FallBackToMirror();
            Assert.AreEqual(LeverSource.Mirror, t.Source);
            Assert.IsTrue(t.IsOn);
            Assert.AreEqual(LeverChange.None, t.Observe(false));
            Assert.AreEqual(LeverChange.TurnedOff, t.Entered());
        }
    }

    public class LeverRuleTests {
        [Test]
        public void ToggleClipSelectsOffAndOn() {
            Assert.IsTrue(ObjectAnimRules.TryMatch(ObjectAnimRules.SwitchType, "w2.lever", out var rule));
            Assert.AreEqual("off", rule.ToggleClip(false).Name);
            Assert.AreEqual("on", rule.ToggleClip(true).Name);
            Assert.AreEqual(ObjectAnimKind.Toggle, rule.Kind);
            Assert.IsTrue(rule.IsToggle);
            Assert.IsFalse(rule.IsPress);
        }

        [Test]
        public void BothWorldsHaveLeverRules() {
            Assert.IsTrue(ObjectAnimRules.TryMatch(ObjectAnimRules.SwitchType, "w3.lever", out _));
        }

        // For2_2.Switch도 클래스 이름이 Switch라 짧은 이름으로는 구분되지 않는다.
        [Test]
        public void ShortNameSwitchDoesNotMatch() {
            Assert.IsFalse(ObjectAnimRules.UsesComponentType("Switch"));
            Assert.IsTrue(ObjectAnimRules.UsesComponentType("HES.Script.Object.For2_2.Switch"), "이벤트형 대포 레버는 Pulse 규칙으로 따로 연결된다");
            Assert.IsTrue(ObjectAnimRules.UsesComponentType("HES.Script.Object.Switch"));
        }

        [Test]
        public void ToggleRulesReactToAnyColliderAndNeedBothClips() {
            foreach (var rule in ObjectAnimRules.All.Where(r => r.IsToggle)) {
                Assert.IsNull(rule.TriggerTag, rule.Id + ": HES Switch는 태그 없이 모든 진입에 토글");
                Assert.IsFalse(rule.Idle.IsEmpty, rule.Id);
                Assert.IsFalse(rule.Pressed.IsEmpty, rule.Id);
            }
        }
    }
}

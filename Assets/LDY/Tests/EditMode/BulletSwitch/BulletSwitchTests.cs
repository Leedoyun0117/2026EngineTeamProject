using LDY.Cannonball.Core;
using LDY.ObjectAnim;
using NUnit.Framework;

namespace LDY.Tests {
    public sealed class BulletHitRulesTests {
        [Test]
        public void BulletComponentCounts() {
            Assert.IsTrue(BulletHitRules.IsBullet("Untagged", new[] { "UnityEngine.Transform", BulletHitRules.BulletTypeName }));
        }

        [Test]
        public void BulletTagCountsWithoutComponent() {
            Assert.IsTrue(BulletHitRules.IsBullet(BulletHitRules.BulletTag, new string[0]));
        }

        [Test]
        public void PlayerNeverCounts() {
            Assert.IsFalse(BulletHitRules.IsBullet(BulletHitRules.PlayerTag, new string[0]));
            Assert.IsFalse(BulletHitRules.IsBullet(BulletHitRules.PlayerTag, new[] { BulletHitRules.BulletTypeName }));
            Assert.IsFalse(BulletHitRules.IsBullet(BulletHitRules.PlayerTag, null));
        }

        [Test]
        public void OtherThingsDoNotCount() {
            Assert.IsFalse(BulletHitRules.IsBullet("Box", new[] { "JJB.Script.MovingBlock.PushableBlock" }));
            Assert.IsFalse(BulletHitRules.IsBullet("Untagged", null));
            Assert.IsFalse(BulletHitRules.IsBullet("Untagged", new[] { "HES.Script.Object.For2_2.Switch" }));
        }
    }

    public sealed class BulletSwitchStateTests {
        [Test]
        public void StartsOff() {
            Assert.IsFalse(new BulletSwitchState().IsOn);
        }

        [Test]
        public void LatchStaysOnForever() {
            var s = new BulletSwitchState();
            Assert.IsTrue(s.Hit());
            Assert.IsFalse(s.Hit(), "두 번째 포탄은 상태를 바꾸지 않는다");
            for (var i = 0; i < 600; i++) Assert.IsFalse(s.Tick(0.1f));
            Assert.IsTrue(s.IsOn);
        }

        [Test]
        public void NonLatchTurnsOffAfterHold() {
            var s = new BulletSwitchState(false, 1f);
            Assert.IsTrue(s.Hit());
            Assert.IsFalse(s.Tick(0.5f));
            Assert.IsTrue(s.IsOn);
            Assert.IsTrue(s.Tick(0.6f));
            Assert.IsFalse(s.IsOn);
        }

        [Test]
        public void NonLatchHitRestartsHold() {
            var s = new BulletSwitchState(false, 1f);
            s.Hit();
            s.Tick(0.9f);
            Assert.IsFalse(s.Hit());
            Assert.IsFalse(s.Tick(0.9f));
            Assert.IsTrue(s.IsOn);
            Assert.IsTrue(s.Tick(0.2f));
        }

        [Test]
        public void TickWhileOffDoesNothing() {
            var s = new BulletSwitchState(false, 1f);
            Assert.IsFalse(s.Tick(5f));
            Assert.IsFalse(s.IsOn);
        }
    }

    public sealed class BulletSwitchRuleTests {
        [Test]
        public void ObjectAnimHasToggleRuleForBulletSwitch() {
            Assert.IsTrue(ObjectAnimRules.UsesComponentType(ObjectAnimRules.BulletSwitchType));
            Assert.IsTrue(ObjectAnimRules.TryMatch(ObjectAnimRules.BulletSwitchType, "w2.lever", out var rule));
            Assert.IsTrue(rule.IsToggle);
            Assert.AreEqual("off", rule.ToggleClip(false).Name);
            Assert.AreEqual("on", rule.ToggleClip(true).Name);
            Assert.IsNull(rule.TriggerTag);
        }

        [Test]
        public void LeverRuleStillMatchesOnlyHesSwitch() {
            Assert.IsTrue(ObjectAnimRules.TryMatch(ObjectAnimRules.SwitchType, "w2.lever", out var rule));
            Assert.AreEqual("LeverW2", rule.Id);
        }
    }
}

using System.Linq;
using LDY.ObjectAnim;
using NUnit.Framework;

namespace LDY.Tests.ObjectAnim {
    public class LockSwitchRuleTests {
        [Test]
        public void LockSwitchRule_UsesOffLitPressedTags() {
            Assert.IsTrue(ObjectAnimRules.TryMatch(ObjectAnimRules.LockSwitchType, "w1.lockswitch", out var rule));
            Assert.AreEqual(ObjectAnimKind.Phase, rule.Kind);
            Assert.IsTrue(rule.Appear.Loop, "lit은 반복");
            CollectionAssert.AreEquivalent(new[] { "off", "lit", "pressed" }, rule.ClipNames().ToArray());
        }

        [Test]
        public void LockSwitchArt_IsFiveFramesWithoutBlanks() {
            Assert.IsTrue(ObjectAnimArt.TryFind("w1.lockswitch", out var art));
            Assert.AreEqual(5, art.FrameCount);
            Assert.AreEqual(0, art.BlankFrames.Length);
            StringAssert.EndsWith("lockswitch_w1.aseprite", art.Path);
        }
    }
}

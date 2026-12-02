using LDY.Hud.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public class AbilityKeyRulesTests {
        // 태영 SkillState 이름 기준(SkillStateMap을 거쳐 HUD 능력으로).
        [TestCase("Cutting", true)]
        [TestCase("TimeStop", true)]
        [TestCase("Opacity", true)]
        [TestCase("ReSizeObj", true)]
        [TestCase("Drag", false)]
        [TestCase("Luminosity", false)]
        [TestCase("Copy", false)]
        [TestCase("Tp", false)]
        public void SelectKeyOnlyForTargetSelectorSkills(string skillState, bool expected) {
            Assert.AreEqual(expected, AbilityKeyRules.UsesSelectTarget(SkillStateMap.Resolve(skillState)));
        }

        [Test]
        public void NoAbilityOrUnmappedHidesSelectKey() {
            Assert.IsFalse(AbilityKeyRules.UsesSelectTarget(AbilitySlotState.Empty));
            Assert.IsFalse(AbilityKeyRules.UsesSelectTarget(SkillStateMap.Resolve("None")));
            Assert.IsFalse(AbilityKeyRules.UsesSelectTarget(AbilitySlotState.Unmapped("Paste")));
        }
    }
}

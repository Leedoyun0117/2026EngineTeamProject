using System.Collections.Generic;
using LDY.Hud.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public class InteractPromptTests {
        private static InteractSnapshot Snap(bool inStage = true, bool locked = false, bool menu = false, bool busy = false,
            bool frozen = false, bool target = false, bool holding = false) =>
            new InteractSnapshot(inStage, locked, menu, busy, frozen, target, holding);

        [Test]
        public void ShowsOnlyWithTargetOrHolding() {
            Assert.IsFalse(InteractPromptRules.ShouldShow(Snap()));
            Assert.IsTrue(InteractPromptRules.ShouldShow(Snap(target: true)));
            Assert.IsTrue(InteractPromptRules.ShouldShow(Snap(holding: true)));
        }

        [Test]
        public void HoldingStillShowsWithoutTarget() =>
            Assert.IsTrue(InteractPromptRules.ShouldShow(Snap(target: false, holding: true)));

        [Test]
        public void HiddenWhenLockedMenuBusyFrozenOrOutsideStage() {
            Assert.IsFalse(InteractPromptRules.ShouldShow(Snap(target: true, locked: true)));
            Assert.IsFalse(InteractPromptRules.ShouldShow(Snap(target: true, menu: true)));
            Assert.IsFalse(InteractPromptRules.ShouldShow(Snap(target: true, busy: true)));
            Assert.IsFalse(InteractPromptRules.ShouldShow(Snap(target: true, frozen: true)));
            Assert.IsFalse(InteractPromptRules.ShouldShow(Snap(holding: true, locked: true)));
            Assert.IsFalse(InteractPromptRules.ShouldShow(Snap(target: true, inStage: false)));
        }

        [Test]
        public void RopeUsesGrabThenRelease() {
            var names = new[] { "RopeInteractable", "JJBInteractable" };
            Assert.AreEqual("로프 잡기", InteractVerbTable.Resolve(names, false));
            Assert.AreEqual("놓기", InteractVerbTable.Resolve(names, true));
        }

        [Test]
        public void LockSwitchUsesPressCaption() {
            var names = new[] { "HorizontalLockSwitch", "JJBInteractable" };
            Assert.AreEqual("스위치 누르기", InteractVerbTable.Resolve(names, false));
        }

        [Test]
        public void UnknownTypeFallsBackToGeneric() {
            var names = new[] { "SomethingNew", "JJBInteractable" };
            Assert.AreEqual(InteractVerbTable.Fallback, InteractVerbTable.Resolve(names, false));
            Assert.AreEqual(InteractVerbTable.HoldingFallback, InteractVerbTable.Resolve(names, true));
            Assert.AreEqual(InteractVerbTable.Fallback, InteractVerbTable.Resolve(null, false));
        }

        [Test]
        public void DerivedTypeMatchesByMostSpecificFirst() {
            var table = new List<InteractVerb> {
                new InteractVerb("Box", "상자 밀기", null),
                new InteractVerb("Lever", "레버 당기기", "놓기")
            };
            Assert.AreEqual("레버 당기기", InteractVerbTable.Resolve(new[] { "Lever", "Box" }, false, table));
            Assert.AreEqual("상자 밀기", InteractVerbTable.Resolve(new[] { "Other", "Box" }, false, table));
            Assert.AreEqual(InteractVerbTable.HoldingFallback, InteractVerbTable.Resolve(new[] { "Box" }, true, table));
        }

        [Test]
        public void ShippedTableCaptionsAreShort() {
            foreach (var entry in InteractVerbTable.Entries) {
                Assert.LessOrEqual(entry.Idle.Length, 8, entry.TypeName);
                Assert.LessOrEqual(entry.Holding.Length, 8, entry.TypeName);
            }
        }

        [Test]
        public void NoStackWhenAbsorbHidden() =>
            Assert.AreEqual(10f, PromptStacker.ResolveY(0f, 10f, 40f, 16f, false, 0f, 10f, 40f, 16f, 2f));

        [Test]
        public void StacksAboveAbsorbWhenOverlapping() =>
            Assert.AreEqual(28f, PromptStacker.ResolveY(5f, 10f, 40f, 16f, true, 0f, 10f, 40f, 16f, 2f));

        [Test]
        public void NoStackWhenFarApartHorizontally() =>
            Assert.AreEqual(10f, PromptStacker.ResolveY(100f, 10f, 40f, 16f, true, 0f, 10f, 40f, 16f, 2f));

        [Test]
        public void NoStackWhenAlreadyHigherAbove() =>
            Assert.AreEqual(60f, PromptStacker.ResolveY(0f, 60f, 40f, 16f, true, 0f, 10f, 40f, 16f, 2f));

        [Test]
        public void MonoDigitsWrapsOnlyDigitRuns() {
            Assert.AreEqual("<mspace=0.6em>00</mspace>:<mspace=0.6em>11</mspace>.<mspace=0.6em>2</mspace>",
                MonoDigits.Wrap("00:11.2", "0.6em"));
        }

        [Test]
        public void MonoDigitsKeepsSameTagStructureWhenDigitsChange() {
            var a = MonoDigits.Wrap("00:00.0", "0.6em");
            var b = MonoDigits.Wrap("59:59.9", "0.6em");
            Assert.AreEqual(a.Length, b.Length);
        }

        [Test]
        public void MonoDigitsHandlesEmptyAndNoDigits() {
            Assert.AreEqual(string.Empty, MonoDigits.Wrap(null, "0.6em"));
            Assert.AreEqual("abc", MonoDigits.Wrap("abc", "0.6em"));
        }
    }
}

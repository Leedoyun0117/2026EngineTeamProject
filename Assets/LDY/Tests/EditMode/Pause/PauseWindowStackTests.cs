using LDY.Pause.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public class PauseWindowStackTests {
        private static PauseWindowStack Opened() {
            var stack = new PauseWindowStack();
            stack.Open();
            return stack;
        }

        [Test]
        public void StartsClosed() {
            var stack = new PauseWindowStack();
            Assert.IsFalse(stack.IsOpen);
            Assert.AreEqual(0, stack.Depth);
        }

        [Test]
        public void OpenShowsMenuOnce() {
            var stack = new PauseWindowStack();
            Assert.IsTrue(stack.Open());
            Assert.AreEqual(PauseWindow.Menu, stack.Current);
            Assert.IsFalse(stack.Open());
            Assert.AreEqual(1, stack.Depth);
        }

        [Test]
        public void PushNeedsOpenMenuAndNoDuplicates() {
            var closed = new PauseWindowStack();
            Assert.IsFalse(closed.Push(PauseWindow.Settings));

            var stack = Opened();
            Assert.IsFalse(stack.Push(PauseWindow.Menu));
            Assert.IsTrue(stack.Push(PauseWindow.Settings));
            Assert.IsFalse(stack.Push(PauseWindow.Settings));
            Assert.AreEqual(PauseWindow.Settings, stack.Current);
        }

        [Test]
        public void BackPopsOneStepThenCloses() {
            var stack = Opened();
            stack.Push(PauseWindow.KeyGuide);
            Assert.AreEqual(PauseBack.Popped, stack.Back());
            Assert.AreEqual(PauseWindow.Menu, stack.Current);
            Assert.IsTrue(stack.IsOpen);
            Assert.AreEqual(PauseBack.Closed, stack.Back());
            Assert.IsFalse(stack.IsOpen);
        }

        [Test]
        public void BackWhenClosedDoesNothing() =>
            Assert.AreEqual(PauseBack.None, new PauseWindowStack().Back());

        [TestCase(PauseWindow.Menu)]
        [TestCase(PauseWindow.Settings)]
        [TestCase(PauseWindow.KeyGuide)]
        public void CloseAllFromAnyWindowLeavesNothingOpen(PauseWindow from) {
            var stack = Opened();
            if (from != PauseWindow.Menu) stack.Push(from);
            Assert.AreEqual(from, stack.Current);
            stack.CloseAll();
            Assert.IsFalse(stack.IsOpen); // IsOpen이 꺼지면 PauseMenu가 TimeFreeze와 입력 잠금을 푼다
            Assert.AreEqual(0, stack.Depth);
        }

        [Test]
        public void CanReopenAfterClose() {
            var stack = Opened();
            stack.Push(PauseWindow.Settings);
            stack.CloseAll();
            Assert.IsTrue(stack.Open());
            Assert.AreEqual(PauseWindow.Menu, stack.Current);
            Assert.AreEqual(1, stack.Depth);
        }

        [Test]
        public void ToggleOpensOnlyInStageAndBlocksWhileLoading() {
            Assert.IsFalse(PauseWindowStack.CanToggle(false, false, false));
            Assert.IsTrue(PauseWindowStack.CanToggle(false, true, false));
            Assert.IsFalse(PauseWindowStack.CanToggle(false, true, true));
            Assert.IsFalse(PauseWindowStack.CanToggle(true, true, true));
            Assert.IsTrue(PauseWindowStack.CanToggle(true, false, false)); // 세션이 끝나도 열린 메뉴는 닫을 수 있다
        }
    }
}

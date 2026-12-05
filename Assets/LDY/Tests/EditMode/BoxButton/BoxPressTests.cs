using LDY.BoxButton.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public class BoxPressTests {
        [Test]
        public void Box_Presses() => Assert.IsTrue(BoxPressRules.IsPresser(true, false, "PushBlock"));

        [Test]
        public void Box_WithBoxTag_Presses() => Assert.IsTrue(BoxPressRules.IsPresser(true, false, "Box"));

        [Test]
        public void Player_DoesNotPress() => Assert.IsFalse(BoxPressRules.IsPresser(false, true, "Player"));

        [Test]
        public void PlayerClone_DoesNotPress() {
            // 복제체는 본체와 같은 프리팹이라 플레이어 컴포넌트가 있고 상자 컴포넌트는 없다.
            Assert.IsFalse(BoxPressRules.IsPresser(false, true, "Player"));
            // 혹시 상자 컴포넌트가 같이 있어도 플레이어 컴포넌트·태그가 있으면 상자가 아니다.
            Assert.IsFalse(BoxPressRules.IsPresser(true, true, "Untagged"));
            Assert.IsFalse(BoxPressRules.IsPresser(true, false, "Player"));
        }

        [Test]
        public void OtherCollider_DoesNotPress() => Assert.IsFalse(BoxPressRules.IsPresser(false, false, "Untagged"));

        [Test]
        public void Latch_StaysPressedAfterBoxLeaves() {
            var state = new BoxPressState();
            Assert.IsTrue(state.Latch);
            Assert.IsTrue(state.Enter(1));
            Assert.IsTrue(state.IsPressed);
            Assert.IsFalse(state.Exit(1));
            Assert.IsTrue(state.IsPressed);
        }

        [Test]
        public void Hold_ReleasesWhenLastBoxLeaves() {
            var state = new BoxPressState(false);
            Assert.IsTrue(state.Enter(1));
            Assert.IsFalse(state.Enter(2));
            Assert.IsFalse(state.Exit(1));
            Assert.IsTrue(state.IsPressed);
            Assert.IsTrue(state.Exit(2));
            Assert.IsFalse(state.IsPressed);
        }

        [Test]
        public void SameBoxTwice_CountsOnce() {
            var state = new BoxPressState(false);
            state.Enter(7);
            state.Enter(7);
            Assert.AreEqual(1, state.BoxCount);
            Assert.IsTrue(state.Exit(7));
        }

        [Test]
        public void Nothing_IsNotPressed() => Assert.IsFalse(new BoxPressState().IsPressed);
    }
}

namespace LDY.Tests {
    public class BoxRejectTests {
        [Test]
        public void PlayerAndCloneAreRejected_BoxIsNot() {
            Assert.IsTrue(LDY.BoxButton.Core.BoxPressRules.IsRejected(false, true, "Player"));
            Assert.IsTrue(LDY.BoxButton.Core.BoxPressRules.IsRejected(false, false, "Player"));
            Assert.IsFalse(LDY.BoxButton.Core.BoxPressRules.IsRejected(true, false, "PushBlock"));
            Assert.IsFalse(LDY.BoxButton.Core.BoxPressRules.IsRejected(false, false, "Untagged"));
        }

        [Test]
        public void SamePerson_ReactsOncePerSecond() {
            var gate = new LDY.BoxButton.Core.RejectGate();
            Assert.IsTrue(gate.TryReact(7, 0f));
            Assert.IsFalse(gate.TryReact(7, 0.5f));
            Assert.IsTrue(gate.TryReact(8, 0.5f));
            Assert.IsTrue(gate.TryReact(7, 1.0f));
        }
    }
}

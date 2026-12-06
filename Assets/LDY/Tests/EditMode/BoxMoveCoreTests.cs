using LDY.BoxMove.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public class BoxMoveCoreTests {
        private const float Dt = 0.016f;

        private static BoxMoveTracker NewTracker() => new BoxMoveTracker(new BoxMoveSettings());

        private static BoxMoveFacts Touch(int side, float input, bool grounded = true) =>
            new BoxMoveFacts(false, 0f, side, input, grounded);

        private static BoxMoveFacts Drag(float offsetX, float input, bool grounded = true, bool rope = false) =>
            new BoxMoveFacts(true, offsetX, 0, input, grounded, rope);

        // ---- 규칙 ----

        [TestCase(1f, 0.2f, 1)]
        [TestCase(-1f, 0.2f, -1)]
        [TestCase(0.19f, 0.2f, 0)]
        [TestCase(-0.1f, 0.2f, 0)]
        [TestCase(0.2f, 0.2f, 1)]
        [TestCase(0.05f, 0f, 1)]
        public void InputSignUsesDeadZone(float input, float deadZone, int expected) {
            Assert.AreEqual(expected, BoxMoveRules.InputSign(input, deadZone));
        }

        [TestCase(0.9f, 0.08f, 0, 1)]
        [TestCase(-0.9f, 0.08f, 1, -1)]
        [TestCase(0.05f, 0.08f, -1, -1)]
        [TestCase(-0.05f, 0.08f, 1, 1)]
        [TestCase(0.01f, 0.08f, 0, 0)]
        public void SideKeepsPreviousInsideDeadZone(float offset, float deadZone, int previous, int expected) {
            Assert.AreEqual(expected, BoxMoveRules.SideFromOffset(offset, deadZone, previous));
        }

        [TestCase(1, 1, BoxMoveKind.Push)]
        [TestCase(-1, -1, BoxMoveKind.Push)]
        [TestCase(-1, 1, BoxMoveKind.Pull)]
        [TestCase(1, -1, BoxMoveKind.Pull)]
        [TestCase(0, 1, BoxMoveKind.Hold)]
        [TestCase(1, 0, BoxMoveKind.Hold)]
        public void DragKindFromInputAndSide(int input, int side, BoxMoveKind expected) {
            Assert.AreEqual(expected, BoxMoveRules.DragKind(input, side));
        }

        // 그림 원본은 오른쪽을 본다. 루트가 Y 180 회전(mirrored)이면 flipX를 반대로 줘야 같은 쪽을 본다.
        [TestCase(1, false, false)]
        [TestCase(-1, false, true)]
        [TestCase(1, true, true)]
        [TestCase(-1, true, false)]
        public void FlipXToFaceBox(int side, bool mirrored, bool expected) {
            Assert.AreEqual(expected, BoxMoveRules.FlipXToFace(side, mirrored));
        }

        [TestCase(false, false, false)]
        [TestCase(true, false, true)]
        [TestCase(false, true, true)]
        [TestCase(true, true, false)]
        public void MirroredWhenExactlyOneFlip(bool rightPointsLeft, bool negativeScale, bool expected) {
            Assert.AreEqual(expected, BoxMoveRules.IsMirrored(rightPointsLeft, negativeScale));
        }

        // JJBPlayerRenderer.FlipX와 같은 규칙: 속도 x 부호로 회전, 0이면 지금 회전 유지.
        [TestCase(1f, false, false)]
        [TestCase(1f, true, false)]
        [TestCase(-1f, false, true)]
        [TestCase(-1f, true, true)]
        [TestCase(0f, false, false)]
        [TestCase(0f, true, true)]
        public void RootTurnFollowsVelocitySign(float velocityX, bool pointsLeftNow, bool expected) {
            Assert.AreEqual(expected, BoxMoveRules.RootPointsLeftAfterTurn(velocityX, pointsLeftNow));
        }

        // 오른쪽 상자를 잡고 왼쪽으로 당기면 루트가 왼쪽으로 돌아도 그림은 상자(오른쪽)를 본다.
        [Test]
        public void PullingAwayStillFacesHeldBox() {
            var pointsLeft = BoxMoveRules.RootPointsLeftAfterTurn(-2f, false);
            var flip = BoxMoveRules.FlipXToFace(1, BoxMoveRules.IsMirrored(pointsLeft, false));
            Assert.IsTrue(flip); // 루트 회전(왼쪽) + flipX = 오른쪽
        }

        // ---- (a) 잡지 않고 몸으로 밀기 ----

        [TestCase(1, 1f, BoxMoveKind.Push, BoxMoveReason.TouchToward)]
        [TestCase(-1, -1f, BoxMoveKind.Push, BoxMoveReason.TouchToward)]
        [TestCase(1, -1f, BoxMoveKind.None, BoxMoveReason.AwayFromTouch)]
        [TestCase(1, 0f, BoxMoveKind.None, BoxMoveReason.NoInput)]
        [TestCase(1, 0.1f, BoxMoveKind.None, BoxMoveReason.NoInput)]
        [TestCase(0, 1f, BoxMoveKind.None, BoxMoveReason.NoBox)]
        public void TouchPush(int side, float input, BoxMoveKind kind, BoxMoveReason reason) {
            var d = NewTracker().Step(Touch(side, input), Dt);
            Assert.AreEqual(kind, d.Kind);
            Assert.AreEqual(reason, d.Reason);
        }

        [Test]
        public void TouchPushNeedsGroundFromStart() {
            var d = NewTracker().Step(Touch(1, 1f, grounded: false), Dt);
            Assert.AreEqual(BoxMoveKind.None, d.Kind);
            Assert.AreEqual(BoxMoveReason.Airborne, d.Reason);
        }

        // ---- (b) 잡고 움직이기 ----

        [TestCase(0.9f, 1f, BoxMoveKind.Push, BoxMoveReason.DragToward, 1)]
        [TestCase(0.9f, -1f, BoxMoveKind.Pull, BoxMoveReason.DragAway, 1)]
        [TestCase(-0.9f, -1f, BoxMoveKind.Push, BoxMoveReason.DragToward, -1)]
        [TestCase(-0.9f, 1f, BoxMoveKind.Pull, BoxMoveReason.DragAway, -1)]
        [TestCase(0.9f, 0f, BoxMoveKind.Hold, BoxMoveReason.DragIdle, 1)]
        public void DragPushPull(float offset, float input, BoxMoveKind kind, BoxMoveReason reason, int side) {
            var d = NewTracker().Step(Drag(offset, input), Dt);
            Assert.AreEqual(kind, d.Kind);
            Assert.AreEqual(reason, d.Reason);
            Assert.AreEqual(side, d.Side);
        }

        [Test]
        public void HoldRemembersLastMove() {
            var t = NewTracker();
            Assert.IsFalse(t.Step(Drag(0.9f, 0f), Dt).HoldPull);
            Assert.AreEqual(BoxMoveKind.Pull, t.Step(Drag(0.9f, -1f), Dt).Kind);
            var hold = t.Step(Drag(0.9f, 0f), Dt);
            Assert.AreEqual(BoxMoveKind.Hold, hold.Kind);
            Assert.IsTrue(hold.HoldPull);
            Assert.AreEqual(BoxMoveKind.Push, t.Step(Drag(0.9f, 1f), Dt).Kind);
            Assert.IsFalse(t.Step(Drag(0.9f, 0f), Dt).HoldPull);
        }

        [Test]
        public void NewGrabStartsHoldAsPush() {
            var t = NewTracker();
            t.Step(Drag(0.9f, -1f), Dt);
            t.Step(Touch(0, 0f), Dt);
            Assert.IsFalse(t.Step(Drag(0.9f, 0f), Dt).HoldPull);
        }

        // 상자가 플레이어 바로 위아래(데드존 안)로 와도 방향이 뒤집히지 않는다.
        [Test]
        public void SideDoesNotFlickerInsideDeadZone() {
            var t = NewTracker();
            Assert.AreEqual(1, t.Step(Drag(0.9f, 1f), Dt).Side);
            var d = t.Step(Drag(-0.03f, 1f), Dt);
            Assert.AreEqual(1, d.Side);
            Assert.AreEqual(BoxMoveKind.Push, d.Kind);
            Assert.AreEqual(-1, t.Step(Drag(-0.5f, 1f), Dt).Side);
        }

        [Test]
        public void GrabInsideDeadZoneFromStartHolds() {
            var d = NewTracker().Step(Drag(0.01f, 1f), Dt);
            Assert.AreEqual(BoxMoveKind.Hold, d.Kind);
            Assert.AreEqual(0, d.Side);
        }

        // ---- 점프·낙하·로프 ----

        [Test]
        public void ShortGroundLossKeepsPushThenAirborneDrops() {
            var settings = new BoxMoveSettings { groundGrace = 0.05f };
            var t = new BoxMoveTracker(settings);
            Assert.AreEqual(BoxMoveKind.Push, t.Step(Drag(0.9f, 1f), Dt).Kind);
            Assert.AreEqual(BoxMoveKind.Push, t.Step(Drag(0.9f, 1f, grounded: false), 0.03f).Kind);
            var air = t.Step(Drag(0.9f, 1f, grounded: false), 0.03f);
            Assert.AreEqual(BoxMoveKind.None, air.Kind);
            Assert.AreEqual(BoxMoveReason.Airborne, air.Reason);
            Assert.AreEqual(BoxMoveKind.Push, t.Step(Drag(0.9f, 1f), Dt).Kind);
        }

        [Test]
        public void AirborneTouchIsNotPush() {
            var t = new BoxMoveTracker(new BoxMoveSettings { groundGrace = 0f });
            t.Step(Touch(1, 1f), Dt);
            Assert.AreEqual(BoxMoveKind.None, t.Step(Touch(1, 1f, grounded: false), Dt).Kind);
        }

        [Test]
        public void RopeIsNeverBoxMove() {
            var d = NewTracker().Step(Drag(0.9f, 1f, rope: true), Dt);
            Assert.AreEqual(BoxMoveKind.None, d.Kind);
            Assert.AreEqual(BoxMoveReason.Rope, d.Reason);
        }

        [Test]
        public void NegativeSettingsAreClamped() {
            var s = new BoxMoveSettings { inputDeadZone = -1f, sideDeadZone = -1f, groundGrace = -1f };
            Assert.AreEqual(0f, s.InputDeadZone);
            Assert.AreEqual(0f, s.SideDeadZone);
            Assert.AreEqual(0f, s.GroundGrace);
        }
    }
}

using System.Collections.Generic;
using LDY.BoxMove.Core;
using LDY.Script;
using NUnit.Framework;
using UnityEngine;

namespace LDY.Tests {
    // 상태기계 쪽: 상자 포즈가 들어오면 어떤 클립을 고르고 언제 멈추는지. 판정 규칙은 BoxMoveCoreTests.
    public class BoxPoseTests {
        private const float Dt = 0.016f;

        [TestCase(BoxMoveKind.Push, BoxPose.Push)]
        [TestCase(BoxMoveKind.Pull, BoxPose.Pull)]
        [TestCase(BoxMoveKind.Hold, BoxPose.Grip)]
        [TestCase(BoxMoveKind.None, BoxPose.None)]
        public void KindMapsToPose(BoxMoveKind kind, BoxPose expected) {
            Assert.AreEqual(expected, BoxPoseRules.PoseFor(kind));
        }

        // 당길 때 몸은 반대로 움직여도(이동 방향 -1) 그림은 상자(1)를 본다.
        [TestCase(PlayerAnimId.Pull, 1, -1, 1)]
        [TestCase(PlayerAnimId.Pull, -1, 1, -1)]
        [TestCase(PlayerAnimId.Push, 1, 1, 1)]
        [TestCase(PlayerAnimId.Push, -1, 1, -1)]
        [TestCase(PlayerAnimId.Pull, 0, -1, -1)]
        [TestCase(PlayerAnimId.Walk, 1, -1, -1)]
        [TestCase(PlayerAnimId.Idle, -1, 1, 1)]
        public void FacesBoxWhileOnBox(PlayerAnimId id, int boxSide, int moveFacing, int expected) {
            Assert.AreEqual(expected, BoxPoseRules.Facing(id, boxSide, moveFacing));
        }

        // 센서 사실 → 판정 → 상태기계 클립까지.
        [TestCase(0.9f, 1f, PlayerAnimId.Push, false)]
        [TestCase(0.9f, -1f, PlayerAnimId.Pull, false)]
        [TestCase(-0.9f, 1f, PlayerAnimId.Pull, false)]
        [TestCase(-0.9f, 0f, PlayerAnimId.Push, true)]
        public void DraggingEndToEnd(float offsetX, float inputX, PlayerAnimId expectedAnim, bool frozen) {
            var tracker = new BoxMoveTracker(new BoxMoveSettings());
            var machine = new PlayerAnimStateMachine(new PlayerAnimRules());
            var box = tracker.Step(new BoxMoveFacts(true, offsetX, 0, inputX), Dt);
            var id = machine.Tick(Input(BoxPoseRules.PoseFor(box.Kind), vx: inputX, holdPull: box.HoldPull));
            Assert.AreEqual(expectedAnim, id);
            Assert.AreEqual(frozen, machine.Frozen);
        }

        private static PlayerAnimInput Input(BoxPose pose, bool grounded = true, float vx = 0.5f, float vy = 0f,
            bool holdPull = false) =>
            new PlayerAnimInput(new Vector2(vx, vy), grounded, false, Dt, false, 0, boxPose: pose, boxHoldPull: holdPull);

        [Test]
        public void PushEntersPushAndLeavesToWalk() {
            var machine = new PlayerAnimStateMachine(new PlayerAnimRules());
            Assert.AreEqual(PlayerAnimId.Push, machine.Tick(Input(BoxPose.Push)));
            Assert.AreEqual(PlayerAnimId.Walk, machine.Tick(Input(BoxPose.None)));
        }

        [Test]
        public void PushWhileBoxDoesNotMove() {
            var machine = new PlayerAnimStateMachine(new PlayerAnimRules());
            Assert.AreEqual(PlayerAnimId.Push, machine.Tick(Input(BoxPose.Push, vx: 0f)));
            Assert.IsFalse(machine.Frozen);
        }

        // 잡고 정지: 마지막 push/pull 첫 프레임에서 멈춘다. 같은 클립이어도 정지로 바뀌면 다시 시작(Changed)한다.
        [Test]
        public void HoldFreezesOnLastMoveFirstFrame() {
            var machine = new PlayerAnimStateMachine(new PlayerAnimRules());
            Assert.AreEqual(PlayerAnimId.Pull, machine.Tick(Input(BoxPose.Pull, vx: -0.5f)));
            Assert.IsFalse(machine.Frozen);

            Assert.AreEqual(PlayerAnimId.Pull, machine.Tick(Input(BoxPose.Grip, vx: 0f, holdPull: true)));
            Assert.IsTrue(machine.Frozen);
            Assert.IsTrue(machine.Changed);
            Assert.AreEqual(0, machine.EntryFrame);

            Assert.AreEqual(PlayerAnimId.Pull, machine.Tick(Input(BoxPose.Grip, vx: 0f, holdPull: true)));
            Assert.IsFalse(machine.Changed);

            Assert.AreEqual(PlayerAnimId.Pull, machine.Tick(Input(BoxPose.Pull, vx: -0.5f)));
            Assert.IsFalse(machine.Frozen);
            Assert.IsTrue(machine.Changed);

            Assert.AreEqual(PlayerAnimId.Push, machine.Tick(Input(BoxPose.Push)));
            Assert.AreEqual(PlayerAnimId.Push, machine.Tick(Input(BoxPose.Grip, vx: 0f)));
            Assert.IsTrue(machine.Frozen);
        }

        [Test]
        public void LeavingHoldUnfreezes() {
            var machine = new PlayerAnimStateMachine(new PlayerAnimRules());
            machine.Tick(Input(BoxPose.Grip, vx: 0f));
            Assert.IsTrue(machine.Frozen);
            Assert.AreEqual(PlayerAnimId.Idle, machine.Tick(Input(BoxPose.None, vx: 0f)));
            Assert.IsFalse(machine.Frozen);
        }

        [Test]
        public void RopeAndDeathOverrideBoxPoses() {
            var machine = new PlayerAnimStateMachine(new PlayerAnimRules());
            var dead = new PlayerAnimInput(Vector2.zero, true, false, Dt, false, 0, dead: true, boxPose: BoxPose.Grip);
            Assert.AreEqual(PlayerAnimId.Death, machine.Tick(dead));
            Assert.IsFalse(machine.Frozen);

            var rope = new PlayerAnimInput(Vector2.zero, false, false, Dt, false, 0, ropeHanging: true, boxPose: BoxPose.Push);
            Assert.IsTrue(RopePose.IsRope(new PlayerAnimStateMachine(new PlayerAnimRules()).Tick(rope)));
        }

        [TestCase(PlayerAnimId.Pull)]
        [TestCase(PlayerAnimId.Grip)]
        [TestCase(PlayerAnimId.Drag)]
        public void MissingBoxArtFallsBackToGrab(PlayerAnimId id) {
            var clips = new Dictionary<PlayerAnimId, string> { { PlayerAnimId.Grab, "grab" } };
            Assert.IsTrue(PlayerAnimFallback.TryResolve(clips, id, out var clip));
            Assert.AreEqual("grab", clip);
        }

        [Test]
        public void NoBoxSourceMeansNoFacts() {
            var set = new PoseSourceSet(null, null);
            Assert.IsFalse(set.BoxFacts.Dragging);
            Assert.AreEqual(0, set.BoxFacts.TouchSide);
            Assert.AreEqual("", set.BoxLabel);
        }
    }
}

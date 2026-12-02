using System.Collections.Generic;
using LDY.Script;
using NUnit.Framework;
using UnityEngine;

namespace LDY.Tests {
    public class BoxPoseTests {
        private const float Dt = 0.016f;

        // 드래그 중: 상자 쪽 입력 = 밀기, 반대 입력 = 당기기, 입력 없음 = 잡고 서기. 공중이어도 같다.
        [TestCase(true, true, 1, 1f, BoxPose.Push)]
        [TestCase(true, true, -1, -1f, BoxPose.Push)]
        [TestCase(true, true, 1, -1f, BoxPose.Pull)]
        [TestCase(true, true, -1, 1f, BoxPose.Pull)]
        [TestCase(true, true, 1, 0f, BoxPose.Grip)]
        [TestCase(true, true, -1, 0.05f, BoxPose.Grip)]
        [TestCase(true, false, 1, -1f, BoxPose.Pull)]
        [TestCase(true, false, 0, 0f, BoxPose.Grip)]
        [TestCase(true, true, 0, 1f, BoxPose.Grip)]
        // 잡지 않음: 땅 위에서 옆면에 붙어 상자 쪽으로 걸을 때만 밀기.
        [TestCase(false, true, 1, 1f, BoxPose.Push)]
        [TestCase(false, true, -1, -1f, BoxPose.Push)]
        [TestCase(false, true, 1, -1f, BoxPose.None)]
        [TestCase(false, false, 1, 1f, BoxPose.None)]
        [TestCase(false, true, 0, 1f, BoxPose.None)]
        [TestCase(false, true, 1, 0.05f, BoxPose.None)]
        [TestCase(false, true, 1, 0f, BoxPose.None)]
        public void Rules(bool joint, bool grounded, int side, float input, BoxPose expected) {
            Assert.AreEqual(expected, BoxPoseRules.Resolve(joint, grounded, side, input));
        }

        [TestCase(BoxPose.Push, PlayerAnimId.Push)]
        [TestCase(BoxPose.Pull, PlayerAnimId.Pull)]
        [TestCase(BoxPose.Grip, PlayerAnimId.Grip)]
        public void PoseMapsToAnim(BoxPose pose, PlayerAnimId expected) {
            Assert.AreEqual(expected, BoxPoseRules.AnimFor(pose));
        }

        // 당길 때 몸은 반대로 움직여도(이동 방향 -1) 그림은 상자(1)를 본다.
        [TestCase(PlayerAnimId.Pull, 1, -1, 1)]
        [TestCase(PlayerAnimId.Pull, -1, 1, -1)]
        [TestCase(PlayerAnimId.Push, 1, 1, 1)]
        [TestCase(PlayerAnimId.Push, -1, 1, -1)]
        [TestCase(PlayerAnimId.Grip, -1, 1, -1)]
        [TestCase(PlayerAnimId.Grip, 1, -1, 1)]
        [TestCase(PlayerAnimId.Pull, 0, -1, -1)]
        [TestCase(PlayerAnimId.Walk, 1, -1, -1)]
        [TestCase(PlayerAnimId.Idle, -1, 1, 1)]
        public void FacesBoxWhileOnBox(PlayerAnimId id, int boxSide, int moveFacing, int expected) {
            Assert.AreEqual(expected, BoxPoseRules.Facing(id, boxSide, moveFacing));
        }

        // 입력 방향과 상자 방향으로 판정한 포즈가 상태기계를 거쳐 바라보는 방향까지 이어지는지.
        [TestCase(1, 1f, PlayerAnimId.Push, 1)]
        [TestCase(1, -1f, PlayerAnimId.Pull, 1)]
        [TestCase(-1, 1f, PlayerAnimId.Pull, -1)]
        [TestCase(-1, 0f, PlayerAnimId.Grip, -1)]
        public void DraggingEndToEnd(int boxSide, float inputX, PlayerAnimId expectedAnim, int expectedFacing) {
            var machine = new PlayerAnimStateMachine(new PlayerAnimRules());
            var pose = BoxPoseRules.Resolve(true, true, boxSide, inputX);
            var id = machine.Tick(Input(pose, vx: inputX));
            var moveFacing = inputX > 0f ? 1 : inputX < 0f ? -1 : -boxSide;
            Assert.AreEqual(expectedAnim, id);
            Assert.AreEqual(expectedFacing, BoxPoseRules.Facing(id, boxSide, moveFacing));
        }

        private static PlayerAnimInput Input(BoxPose pose, bool grounded = true, float vx = 0.5f, float vy = 0f) =>
            new PlayerAnimInput(new Vector2(vx, vy), grounded, false, Dt, false, 0, boxPose: pose);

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
        }

        [Test]
        public void SwitchesBetweenPushPullGrip() {
            var machine = new PlayerAnimStateMachine(new PlayerAnimRules());
            Assert.AreEqual(PlayerAnimId.Grip, machine.Tick(Input(BoxPose.Grip, vx: 0f)));
            Assert.AreEqual(PlayerAnimId.Pull, machine.Tick(Input(BoxPose.Pull, vx: -0.5f)));
            Assert.IsTrue(machine.Changed);
            Assert.AreEqual(PlayerAnimId.Push, machine.Tick(Input(BoxPose.Push)));
            Assert.AreEqual(PlayerAnimId.Grip, machine.Tick(Input(BoxPose.Grip, vx: 0f)));
        }

        [TestCase(BoxPose.Grip, PlayerAnimId.Grip)]
        [TestCase(BoxPose.Pull, PlayerAnimId.Pull)]
        [TestCase(BoxPose.Push, PlayerAnimId.Push)]
        public void HeldBoxPoseWinsEvenInAir(BoxPose pose, PlayerAnimId expected) {
            var machine = new PlayerAnimStateMachine(new PlayerAnimRules());
            Assert.AreEqual(expected, machine.Tick(Input(pose, false, 0f, -3f)));
        }

        [Test]
        public void RopeAndDeathOverrideBoxPoses() {
            var machine = new PlayerAnimStateMachine(new PlayerAnimRules());
            var dead = new PlayerAnimInput(Vector2.zero, true, false, Dt, false, 0, dead: true, boxPose: BoxPose.Grip);
            Assert.AreEqual(PlayerAnimId.Death, machine.Tick(dead));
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
        public void NoBoxSourceMeansNoPose() {
            var set = new PoseSourceSet(null, null);
            Assert.AreEqual(BoxPose.None, set.BoxPose);
            Assert.AreEqual(0, set.BoxSide);
        }
    }
}

using System.Collections.Generic;
using LDY.Script;
using NUnit.Framework;
using UnityEngine;

namespace LDY.Tests {
    public class BoxPoseTests {
        private const float Dt = 0.016f;

        [TestCase(true, false, 0, 0f, BoxPose.Drag)]
        [TestCase(true, true, 1, -1f, BoxPose.Drag)]
        [TestCase(false, true, 1, 1f, BoxPose.Push)]
        [TestCase(false, true, -1, -1f, BoxPose.Push)]
        [TestCase(false, true, 1, -1f, BoxPose.None)]
        [TestCase(false, false, 1, 1f, BoxPose.None)]
        [TestCase(false, true, 0, 1f, BoxPose.None)]
        [TestCase(false, true, 1, 0.05f, BoxPose.None)]
        public void Rules(bool joint, bool grounded, int side, float input, BoxPose expected) {
            Assert.AreEqual(expected, BoxPoseRules.Resolve(joint, grounded, side, input));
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
        public void DragWinsEvenInAir() {
            var machine = new PlayerAnimStateMachine(new PlayerAnimRules());
            Assert.AreEqual(PlayerAnimId.Drag, machine.Tick(Input(BoxPose.Drag, false, 0f, -3f)));
        }

        [Test]
        public void RopeAndDeathOverrideBoxPoses() {
            var machine = new PlayerAnimStateMachine(new PlayerAnimRules());
            var dead = new PlayerAnimInput(Vector2.zero, true, false, Dt, false, 0, dead: true, boxPose: BoxPose.Drag);
            Assert.AreEqual(PlayerAnimId.Death, machine.Tick(dead));
        }

        [Test]
        public void DragFallsBackToGrabUntilArtExists() {
            var clips = new Dictionary<PlayerAnimId, string> { { PlayerAnimId.Grab, "grab" } };
            Assert.IsTrue(PlayerAnimFallback.TryResolve(clips, PlayerAnimId.Drag, out var clip));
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

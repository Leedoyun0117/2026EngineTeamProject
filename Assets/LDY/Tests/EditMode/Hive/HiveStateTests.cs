using LDY.Hive.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public class HiveStateTests {
        // 속도 6 이상(각도는 0이면 미사용), 시작 대기 1초, 연속 0.1초, 흩어짐 0.5초
        private static HiveTuning Tuning(float angle = 0f) => new HiveTuning(6f, angle, 1f, 0.1f, 0.5f);

        private static HiveState Armed(HiveTuning tuning) {
            var state = new HiveState(tuning);
            state.Tick(1.01f, 0f, 0f); // 시작 대기 지나감
            return state;
        }

        private static HiveState Falling() {
            var state = Armed(Tuning());
            Assert.AreEqual(HiveEvent.Released, state.Tick(0.2f, 9f, 0f));
            return state;
        }

        private static HiveState Grounded() {
            var state = Falling();
            Assert.IsTrue(state.LandOnGround());
            return state;
        }

        [Test]
        public void HangingHasOnlyHarmlessDecorBees() {
            var state = new HiveState(Tuning());
            Assert.AreEqual(HivePhase.Hanging, state.Phase);
            Assert.AreEqual(SwarmMode.Orbit, state.Swarm);
            Assert.IsFalse(state.AreBeesLethal); // 매달림 중 공격 벌 없음
            Assert.IsFalse(state.EmitsBees);
        }

        [Test]
        public void NoPlayerProximityEverChangesTheSwarm() {
            var state = Armed(Tuning());
            for (var i = 0; i < 50; i++)
                state.Tick(0.02f, 0f, 0f);
            Assert.AreEqual(SwarmMode.Orbit, state.Swarm);
            Assert.IsFalse(state.AreBeesLethal);
        }

        [Test]
        public void HangingHiveKillsOnContactButNothingElseDoes() {
            var hanging = new HiveState(Tuning());
            Assert.IsTrue(hanging.IsHiveLethal); // 매달림 중 접촉 사망
            var falling = Falling();
            Assert.IsFalse(falling.IsHiveLethal);
            var grounded = Grounded();
            Assert.IsFalse(grounded.IsHiveLethal); // 바닥에 남은 벌집 자체는 통과 가능
            Assert.IsTrue(grounded.Crush());
            Assert.IsFalse(grounded.IsHiveLethal);
        }

        [Test]
        public void DecorBeesAreHarmlessWhileHangingAndFalling() {
            var state = Armed(Tuning());
            Assert.AreEqual(SwarmMode.Orbit, state.Swarm);
            Assert.IsFalse(state.AreBeesLethal);
            state.Tick(0.2f, 9f, 0f);
            Assert.AreEqual(SwarmMode.Follow, state.Swarm);
            Assert.IsFalse(state.AreBeesLethal);
        }

        [Test]
        public void SlowSwingKeepsHanging() {
            var state = Armed(Tuning());
            for (var i = 0; i < 100; i++)
                Assert.AreEqual(HiveEvent.None, state.Tick(0.02f, 5.9f, 0f));
            Assert.AreEqual(HivePhase.Hanging, state.Phase);
        }

        [Test]
        public void FastSwingReleasesAfterConfirmTime() {
            var state = Armed(Tuning());
            Assert.AreEqual(HiveEvent.None, state.Tick(0.05f, 7f, 0f));
            Assert.AreEqual(HiveEvent.Released, state.Tick(0.06f, 7f, 0f));
            Assert.AreEqual(HivePhase.Falling, state.Phase);
            Assert.IsTrue(state.CanBeCrushed);
        }

        [Test]
        public void ShortSpikeBelowConfirmTimeDoesNotRelease() {
            var state = Armed(Tuning());
            Assert.AreEqual(HiveEvent.None, state.Tick(0.05f, 9f, 0f));
            Assert.AreEqual(HiveEvent.None, state.Tick(0.05f, 1f, 0f)); // 끊기면 처음부터
            Assert.AreEqual(HiveEvent.None, state.Tick(0.05f, 9f, 0f));
            Assert.AreEqual(HivePhase.Hanging, state.Phase);
        }

        [Test]
        public void SwingDuringArmDelayIsIgnored() {
            var state = new HiveState(Tuning());
            Assert.AreEqual(HiveEvent.None, state.Tick(0.5f, 20f, 0f));
            Assert.AreEqual(HivePhase.Hanging, state.Phase);
        }

        [Test]
        public void AngleAmplitudeAlsoReleasesWhenEnabledAndIsIgnoredWhenNot() {
            Assert.AreEqual(HiveEvent.Released, Armed(Tuning(45f)).Tick(0.2f, 0f, -50f));
            Assert.AreEqual(HiveEvent.None, Armed(Tuning(0f)).Tick(0.2f, 0f, 80f));
        }

        [Test]
        public void NeverReattachesOnceFalling() {
            var state = Falling();
            state.Tick(1f, 0f, 0f);
            Assert.AreEqual(HivePhase.Falling, state.Phase);
        }

        [Test]
        public void DropIsVerticalAtTheRopeAnchorX() {
            Assert.AreEqual(44.5f, DropRule.DropX(44.5f)); // 흔들리던 중이라도 로프 고정점의 x
            Assert.AreEqual(0f, DropRule.HorizontalVelocity);
        }

        [Test]
        public void LandingOnTrapCrushesAndRemovesEveryBee() {
            var state = Falling();
            Assert.IsTrue(state.Crush());
            Assert.AreEqual(HivePhase.Crushed, state.Phase);
            Assert.AreEqual(SwarmMode.Scatter, state.Swarm);
            Assert.IsFalse(state.AreBeesLethal);
            Assert.AreEqual(0f, state.ScatterProgress, 0.0001f);

            state.Tick(0.25f, 0f, 0f);
            Assert.AreEqual(SwarmMode.Scatter, state.Swarm);
            Assert.AreEqual(0.5f, state.ScatterProgress, 0.0001f);
            state.Tick(0.3f, 0f, 0f);
            Assert.AreEqual(SwarmMode.None, state.Swarm); // 흩어진 뒤 벌 없음
            Assert.IsFalse(state.CanBeCrushed);
            Assert.IsFalse(state.EmitsBees);
        }

        [Test]
        public void TrapCannotCrushAHangingHive() {
            var state = Armed(Tuning());
            Assert.IsFalse(state.Crush());
            Assert.AreEqual(HivePhase.Hanging, state.Phase);
        }

        [Test]
        public void LandingOnGroundKeepsTheHiveAndTurnsDecorBeesIntoChasers() {
            var state = Falling();
            Assert.IsTrue(state.LandOnGround());
            Assert.AreEqual(HivePhase.Grounded, state.Phase); // 깨지지 않고 남는다
            Assert.AreEqual(SwarmMode.Chase, state.Swarm);
            Assert.IsTrue(state.AreBeesLethal);
            Assert.IsTrue(state.EmitsBees);

            state.Tick(100f, 0f, 0f); // 시간이 지나도 사라지지 않는다
            Assert.AreEqual(HivePhase.Grounded, state.Phase);
            Assert.AreEqual(SwarmMode.Chase, state.Swarm);
        }

        [Test]
        public void GroundCanOnlyBeReachedFromFallingAndOnlyOnce() {
            var hanging = Armed(Tuning());
            Assert.IsFalse(hanging.LandOnGround());
            var grounded = Grounded();
            Assert.IsFalse(grounded.LandOnGround());
            Assert.AreEqual(HivePhase.Grounded, grounded.Phase);
        }

        [Test]
        public void TrapTouchingAGroundedHiveCrushesItAndRemovesEveryBee() {
            var state = Grounded();
            Assert.IsTrue(state.CanBeCrushed);
            Assert.IsTrue(state.Crush());
            Assert.AreEqual(HivePhase.Crushed, state.Phase);
            Assert.AreEqual(SwarmMode.Scatter, state.Swarm);
            Assert.IsFalse(state.AreBeesLethal); // 흩어지는 동안에도 해롭지 않다
            Assert.IsFalse(state.EmitsBees);
            state.Tick(1f, 0f, 0f);
            Assert.AreEqual(SwarmMode.None, state.Swarm);
        }

        [Test]
        public void CrushingTwiceIsRefused() {
            var state = Falling();
            Assert.IsTrue(state.Crush());
            Assert.IsFalse(state.Crush());
            Assert.IsFalse(state.LandOnGround());
            Assert.AreEqual(HivePhase.Crushed, state.Phase);

            var grounded = Grounded();
            Assert.IsTrue(grounded.Crush());
            Assert.IsFalse(grounded.Crush());
        }

        [Test]
        public void ZeroScatterSecondsRemovesBeesImmediately() {
            var state = new HiveState(new HiveTuning(6f, 0f, 0f, 0f, 0f));
            state.Tick(0.1f, 9f, 0f);
            Assert.IsTrue(state.Crush());
            Assert.AreEqual(SwarmMode.None, state.Swarm);
        }

        [Test]
        public void ZeroDeltaTimeChangesNothing() {
            var state = new HiveState(Tuning());
            Assert.AreEqual(HiveEvent.None, state.Tick(0f, 99f, 0f));
            Assert.AreEqual(SwarmMode.Orbit, state.Swarm);
        }

        [Test]
        public void NewStateIsFreshSoRestartResetsEverything() {
            var used = Grounded();
            Assert.AreEqual(HivePhase.Grounded, used.Phase);
            var fresh = new HiveState(Tuning()); // 재시작 = 씬을 다시 불러 새 상태로 시작
            Assert.AreEqual(HivePhase.Hanging, fresh.Phase);
            Assert.AreEqual(SwarmMode.Orbit, fresh.Swarm);
        }
    }

    public class BeeSpawnClockTests {
        [Test]
        public void EmitsOneBeePerInterval() {
            var clock = new BeeSpawnClock(1f);
            Assert.AreEqual(0, clock.Step(0.5f, 3, 6));
            Assert.AreEqual(1, clock.Step(0.5f, 3, 6));
            Assert.AreEqual(0, clock.Step(0.5f, 4, 6));
            Assert.AreEqual(1, clock.Step(0.5f, 4, 6));
        }

        [Test]
        public void StopsAtTheMaximumCount() {
            var clock = new BeeSpawnClock(0.1f);
            var count = 3;
            for (var i = 0; i < 1000; i++)
                count += clock.Step(0.05f, count, 6);
            Assert.AreEqual(6, count);
        }

        [Test]
        public void ResumesWhenASlotOpens() {
            var clock = new BeeSpawnClock(0.1f);
            Assert.AreEqual(0, clock.Step(5f, 6, 6));
            Assert.AreEqual(1, clock.Step(0.1f, 5, 6));
        }

        [Test]
        public void SpacingBetweenBeesMatchesTheInterval() {
            var clock = new BeeSpawnClock(1.5f);
            var count = 0;
            var times = new System.Collections.Generic.List<float>();
            for (var i = 1; i <= 1000; i++) {
                var added = clock.Step(0.01f, count, 100);
                count += added;
                if (added > 0)
                    times.Add(i * 0.01f);
            }

            Assert.GreaterOrEqual(times.Count, 5);
            for (var i = 1; i < times.Count; i++)
                Assert.AreEqual(1.5f, times[i] - times[i - 1], 0.03f);
        }
    }

    public class OrbitBeeTests {
        private static readonly OrbitTuning Tuning = new OrbitTuning(1f, 0.3f, 1.2f, 0.3f, 3f, 7f, 0.7f, 3f);

        [Test]
        public void BeesStartAtDifferentPhasesAndRadii() {
            var a = OrbitBee.Create(0, 3, Tuning, 0.1f, 0.2f, 0.3f);
            var b = OrbitBee.Create(1, 3, Tuning, 0.5f, 0.9f, 0.6f);
            var c = OrbitBee.Create(2, 3, Tuning, 0.9f, 0.5f, 0.1f);
            Assert.AreNotEqual(a.Angle, b.Angle);
            Assert.AreNotEqual(b.Angle, c.Angle);
            Assert.AreNotEqual(a.Radius, b.Radius);
            Assert.IsTrue(a.Radius >= 0.7f - 0.0001f && a.Radius <= 1.3f + 0.0001f);
            Assert.IsTrue(b.Radius >= 0.7f - 0.0001f && b.Radius <= 1.3f + 0.0001f);
        }

        [Test]
        public void StaysWithinTheOrbitAroundTheHive() {
            var bee = OrbitBee.Create(0, 3, Tuning, 0.3f, 0.5f, 0.5f);
            for (var i = 0; i < 2000; i++) {
                bee.Step(0.02f, Tuning, 0.5f);
                var x = bee.OffsetX;
                var y = bee.OffsetY(Tuning);
                Assert.LessOrEqual(System.Math.Sqrt(x * x + y * y), bee.Radius + 0.0001f);
                Assert.LessOrEqual(System.Math.Abs(y), bee.Radius * 0.7f + 0.0001f);
            }
        }

        [Test]
        public void SometimesFlipsDirectionButNotConstantly() {
            var bee = OrbitBee.Create(0, 3, Tuning, 0.3f, 0.5f, 0.5f);
            var first = bee.TargetSpeed;
            var flips = 0;
            var last = first;
            for (var i = 0; i < 3000; i++) { // 60초
                bee.Step(0.02f, Tuning, 0.5f);
                if (System.Math.Sign(bee.TargetSpeed) != System.Math.Sign(last)) {
                    flips++;
                    last = bee.TargetSpeed;
                }
            }

            Assert.GreaterOrEqual(flips, 6);  // 3~7초마다
            Assert.LessOrEqual(flips, 20);
        }

        [Test]
        public void TurnsAroundSmoothlyWithoutSnappingSpeed() {
            var bee = OrbitBee.Create(0, 3, Tuning, 0.3f, 0.5f, 0.5f);
            bee.FlipTimer = 0.001f;
            var before = bee.Speed;
            bee.Step(0.02f, Tuning, 0.5f);
            Assert.AreNotEqual(System.Math.Sign(before), System.Math.Sign(bee.TargetSpeed));
            Assert.AreEqual(System.Math.Sign(before), System.Math.Sign(bee.Speed)); // 속도는 한 틱에 뒤집히지 않는다
        }
    }

    public class ContactKillRuleTests {
        [Test]
        public void KillsOnlyWhileHangingAndPlayerStandsOnGround() {
            Assert.IsTrue(ContactKillRule.ShouldKill(true, true));
            Assert.IsFalse(ContactKillRule.ShouldKill(true, false)); // 로프에 매달리거나 공중
            Assert.IsFalse(ContactKillRule.ShouldKill(false, true)); // 매달린 벌집이 아님(낙하 중, 바닥, 부서진 뒤)
            Assert.IsFalse(ContactKillRule.ShouldKill(false, false));
        }

        [Test]
        public void FeetOnOrNearGroundCountAsStanding() {
            Assert.IsTrue(GroundedJudge.IsGrounded(true, 0f, 0.15f));
            Assert.IsTrue(GroundedJudge.IsGrounded(true, 0.15f, 0.15f));
            Assert.IsTrue(GroundedJudge.IsGrounded(true, -0.03f, 0.15f)); // 발이 땅에 살짝 파고듦
        }

        [Test]
        public void FeetAboveTheProbeDistanceAreNotStanding() {
            Assert.IsFalse(GroundedJudge.IsGrounded(true, 0.16f, 0.15f)); // 점프 직후
            Assert.IsFalse(GroundedJudge.IsGrounded(true, 1f, 0.15f));    // 로프에 매달려 땅과 떨어짐
        }

        [Test]
        public void NoGroundBelowMeansNotStanding() {
            Assert.IsFalse(GroundedJudge.IsGrounded(false, 0f, 0.15f));
        }

        [Test]
        public void HangingOnTheRopeNearTheHiveDoesNotKill() {
            // 로프에 매달린 플레이어는 발밑 Ground가 멀다
            var standing = GroundedJudge.IsGrounded(true, 1.4f, 0.15f);
            Assert.IsFalse(ContactKillRule.ShouldKill(true, standing));
            // 바닥을 걸어 지나가는 플레이어는 죽는다
            var walking = GroundedJudge.IsGrounded(true, 0.02f, 0.15f);
            Assert.IsTrue(ContactKillRule.ShouldKill(true, walking));
        }
    }

    public class SwingFilterTests {
        [Test]
        public void ConstantMotionConvergesToTrueVelocity() {
            var filter = new SwingFilter(0.08f);
            for (var i = 0; i < 100; i++)
                filter.Step(i * 0.02f * 3f, i * 0.02f * -4f, 0.02f);
            Assert.AreEqual(3f, filter.VelocityX, 0.01f);
            Assert.AreEqual(-4f, filter.VelocityY, 0.01f);
            Assert.AreEqual(5f, filter.Speed, 0.02f);
        }

        [Test]
        public void FirstSampleGivesNoVelocity() {
            var filter = new SwingFilter(0.08f);
            filter.Step(10f, 10f, 0.02f);
            Assert.AreEqual(0f, filter.Speed);
        }

        [Test]
        public void ZeroDeltaTimeIsIgnored() {
            var filter = new SwingFilter(0.08f);
            filter.Step(0f, 0f, 0.02f);
            filter.Step(5f, 0f, 0f);
            Assert.AreEqual(0f, filter.Speed);
        }

        [Test]
        public void RopeAngleIsZeroStraightDownAndSignedSideways() {
            Assert.AreEqual(0f, RopeAngle.Degrees(0f, 10f, 0f, 6f), 0.001f);
            Assert.AreEqual(45f, RopeAngle.Degrees(0f, 10f, 1f, 9f), 0.001f);
            Assert.AreEqual(-90f, RopeAngle.Degrees(0f, 10f, -3f, 10f), 0.001f);
        }
    }
}

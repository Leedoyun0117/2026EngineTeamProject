using NUnit.Framework;

namespace LDY.Tests {
    using LDY.Spider;

    public class AttackZoneTests {
        private static readonly AttackZone Zone = new AttackZone(56f, 2f, 68f, 8f);

        [Test]
        public void ContainsPointsInsideIncludingEdges() {
            Assert.IsTrue(Zone.Contains(60f, 3f));
            Assert.IsTrue(Zone.Contains(56f, 2f));
            Assert.IsTrue(Zone.Contains(68f, 8f));
        }

        [Test]
        public void ExcludesPointsOutsideOnEachSide() {
            Assert.IsFalse(Zone.Contains(55.9f, 3f));
            Assert.IsFalse(Zone.Contains(68.1f, 3f));
            Assert.IsFalse(Zone.Contains(60f, 1.9f));
            Assert.IsFalse(Zone.Contains(60f, 8.1f));
        }

        [Test]
        public void ReversedCornersAreNormalized() {
            var zone = new AttackZone(68f, 8f, 56f, 2f);
            Assert.IsTrue(zone.Contains(60f, 3f));
        }
    }

    public class ReachGeometryTests {
        [Test]
        public void HorizontalReachFollowsPythagoras() {
            Assert.AreEqual(6f, ReachGeometry.Horizontal(10f, 8f, 0f), 1e-4f);
            Assert.AreEqual(5.9f, ReachGeometry.Horizontal(10f, 8f, 0.1f), 1e-4f);
        }

        [Test]
        public void LegThatIsTooShortCannotTouchGround() {
            Assert.Less(ReachGeometry.Horizontal(10f, 10f, 0f), 0f);
            Assert.Less(ReachGeometry.Horizontal(10f, 12f, 0f), 0f);
        }

        [Test]
        public void SpiderHeightOfTheStageStillTouchesGround() {
            // 소켓 y 약 10.4, 바닥 y 2 → 낙차 8.4, 다리 길이 10
            Assert.Greater(ReachGeometry.Horizontal(10f, 8.4f, 0.1f), 5f);
        }
    }

    public class ZoneAttackTests {
        private static readonly float[] LegX = { 66.96f, 67.31f, 67.71f, 68.11f };
        private static readonly float[] Horizontal = { 5.4f, 5.4f, 5.3f, 5.3f };

        private static SpiderBrain Create(float[] horizontal = null) {
            return new SpiderBrain(new SpiderBrainConfig {
                LegCount = 4, AimDuration = 0.4f, TelegraphTime = 1f, LockTime = 0.6f, StuckTime = 2f,
                RetractTime = 1f, Cooldown = 1f, SeversToDefeat = 2, FleeTime = 3f, Standoff = 4.5f,
                ArriveTolerance = 0.3f, Pinned = true, ZoneGated = true, LegHorizontal = horizontal ?? Horizontal,
                Reach = new[] {
                    new LegReach(3.5f, 6.5f), new LegReach(2f, 5.5f), new LegReach(2f, 5.5f), new LegReach(3.5f, 6.5f)
                }
            }, () => 0f);
        }

        private static void Advance(SpiderBrain brain, float playerX, bool inZone) {
            brain.PlayerInZone = inZone;
            brain.Tick(1.1f, playerX, 67f, LegX);
            brain.PlayerInZone = inZone;
            brain.Tick(0.5f, playerX, 67f, LegX);
        }

        [Test]
        public void PlayerOutsideZoneNeverTriggersAttack() {
            var brain = Create();
            for (var i = 0; i < 40; i++) {
                brain.PlayerInZone = false;
                brain.Tick(0.3f, 62f, 67f, LegX);
                Assert.IsTrue(brain.State == SpiderState.Idle || brain.State == SpiderState.Aim);
            }
        }

        [Test]
        public void PlayerInsideZoneStartsTelegraph() {
            var brain = Create();
            Advance(brain, 64f, true);

            Assert.AreEqual(SpiderState.Telegraph, brain.State);
        }

        [Test]
        public void ReachableTargetIsStruckExactly() {
            var brain = Create();
            Advance(brain, 64f, true);

            Assert.AreEqual(64f, brain.TargetX, 1e-4f);
        }

        [Test]
        public void TargetBeyondReachIsPulledToTheFarthestPoint() {
            var brain = Create();
            Advance(brain, 57f, true);

            Assert.AreEqual(SpiderState.Telegraph, brain.State);
            Assert.AreEqual(66.96f - 5.4f, brain.TargetX, 1e-3f);
            Assert.AreEqual(0, brain.ActiveLeg);
        }

        [Test]
        public void TargetStaysClampedWhileThePlayerKeepsRunningAway() {
            var brain = Create();
            Advance(brain, 64f, true);
            brain.PlayerInZone = true;
            brain.Tick(0.2f, 56f, 67f, LegX);

            Assert.AreEqual(66.96f - 5.4f, brain.TargetX, 1e-3f);
        }

        [Test]
        public void NoLegReachesGroundMeansNoAttack() {
            var brain = Create(new[] { -1f, -1f, -1f, -1f });
            Advance(brain, 64f, true);

            Assert.AreEqual(SpiderState.Idle, brain.State);
            Assert.AreEqual(-1, brain.ActiveLeg);
        }

        [Test]
        public void LeavingTheZoneBeforeAimEndsCancelsTheAttack() {
            var brain = Create();
            brain.PlayerInZone = true;
            brain.Tick(1.1f, 64f, 67f, LegX);
            Assert.AreEqual(SpiderState.Aim, brain.State);

            brain.PlayerInZone = false;
            brain.Tick(0.1f, 64f, 67f, LegX);

            Assert.AreEqual(SpiderState.Idle, brain.State);
            StringAssert.Contains("구역", brain.LastReason);
        }

        [Test]
        public void ZoneModeNeverRepositions() {
            var brain = Create();
            for (var i = 0; i < 100; i++) {
                brain.PlayerInZone = i % 2 == 0;
                brain.Tick(0.3f, 100f, 67f, LegX);
                Assert.AreNotEqual(SpiderState.Reposition, brain.State);
            }
        }
    }

    public class DefeatAndWallTests {
        [Test]
        public void BodyKillRaisesDefeatedExactlyOnce() {
            var vitality = new SpiderVitality();
            var latch = new DefeatLatch();
            var raised = 0;
            for (var i = 0; i < 3; i++)
                if (vitality.TryKill(false) && latch.TryRaise())
                    raised++;

            Assert.AreEqual(1, raised);
        }

        [Test]
        public void FleeingSpiderCannotBeKilledSoOnlyFleeRaisesDefeated() {
            var vitality = new SpiderVitality();
            var latch = new DefeatLatch();
            var raised = 0;
            if (latch.TryRaise())
                raised++;
            if (vitality.TryKill(true) && latch.TryRaise())
                raised++;

            Assert.AreEqual(1, raised);
        }

        [Test]
        public void KillAfterDefeatDoesNotRaiseAgain() {
            var latch = new DefeatLatch();
            Assert.IsTrue(latch.TryRaise());
            Assert.IsFalse(latch.TryRaise());
        }

        [Test]
        public void WallBlocksUntilDefeatedThenStaysOff() {
            var gate = new BlockWallGate();
            Assert.IsTrue(gate.Blocking);

            gate.OnDefeated();
            Assert.IsFalse(gate.Blocking);

            gate.OnDefeated();
            Assert.IsFalse(gate.Blocking);
        }

        [Test]
        public void WallTurnsOffWhenBodyKillRaisesDefeated() {
            var vitality = new SpiderVitality();
            var latch = new DefeatLatch();
            var gate = new BlockWallGate();
            Assert.IsTrue(gate.Blocking);

            if (vitality.TryKill(false) && latch.TryRaise())
                gate.OnDefeated();

            Assert.IsFalse(gate.Blocking);
        }
    }
}

namespace LDY.Tests {
    using LDY.Spider;

    public class ZoneEntryGateTests {
        [Test]
        public void WaitsForTheDelayAfterEntering() {
            var gate = new ZoneEntryGate(0.4f);
            Assert.IsFalse(gate.Step(true, 0.2f));
            Assert.IsFalse(gate.Step(true, 0.1f));
            Assert.IsTrue(gate.Step(true, 0.2f));
        }

        [Test]
        public void LeavingTheZoneRestartsTheWait() {
            var gate = new ZoneEntryGate(0.4f);
            gate.Step(true, 0.5f);
            Assert.IsFalse(gate.Step(false, 0.1f));
            Assert.IsFalse(gate.Step(true, 0.3f));
            Assert.IsTrue(gate.Step(true, 0.2f));
        }

        [Test]
        public void NeverReadyWhileOutside() {
            var gate = new ZoneEntryGate(0.4f);
            for (var i = 0; i < 20; i++)
                Assert.IsFalse(gate.Step(false, 0.5f));
        }

        [Test]
        public void NewDefaultZoneBoundaries() {
            var zone = new AttackZone(60f, 2f, 63.5f, 3.6f);
            Assert.IsTrue(zone.Contains(61f, 2.5f));
            Assert.IsFalse(zone.Contains(56f, 2.5f));  // 예전 구역 왼쪽 끝은 이제 밖
            Assert.IsFalse(zone.Contains(64f, 2.5f));  // 벽 뒤
            Assert.IsFalse(zone.Contains(62f, 6f));    // 키+1칸 위
        }
    }
}

namespace LDY.Tests {
    using LDY.Spider;

    public class RepeatedAttackTests {
        private static readonly float[] LegX = { 66.96f, 67.31f, 67.71f, 68.11f };
        private static readonly float[] Horizontal = { 7.8f, 7.8f, 7.8f, 7.8f };

        private static SpiderBrain Create() {
            return new SpiderBrain(new SpiderBrainConfig {
                LegCount = 4, AimDuration = 0.4f, TelegraphTime = 1.35f, LockTime = 1f, StuckTime = 2f,
                RetractTime = 1f, Cooldown = 1.2f, SeversToDefeat = 2, FleeTime = 3f, Standoff = 4.5f,
                ArriveTolerance = 0.3f, Pinned = true, ZoneGated = true, LegHorizontal = Horizontal,
                Reach = new[] {
                    new LegReach(3.5f, 6.5f), new LegReach(2f, 5.5f), new LegReach(2f, 5.5f), new LegReach(3.5f, 6.5f)
                }
            }, () => 0f);
        }

        // 컨트롤러처럼 매 틱 돌린다. Stab은 다리 끝이 닿아야 끝나므로(TipArrived) 닿은 것으로 본다.
        private static int CountAttacks(SpiderBrain brain, float seconds, bool inZone) {
            var attacks = 0;
            var previous = brain.State;
            for (var t = 0f; t < seconds; t += 0.02f) {
                brain.PlayerInZone = inZone;
                brain.Tick(0.02f, 62f, 67f, LegX);
                if (brain.State == SpiderState.Stab)
                    brain.TipArrived();
                if (brain.State == SpiderState.Telegraph && previous != SpiderState.Telegraph)
                    attacks++;
                previous = brain.State;
            }

            return attacks;
        }

        [Test]
        public void KeepsAttackingWhilePlayerStaysInTheZone() {
            var attacks = CountAttacks(Create(), 40f, true);

            Assert.GreaterOrEqual(attacks, 5);
        }

        [Test]
        public void ReturnsToIdleAfterEachAttackAndStartsAnother() {
            var brain = Create();
            var idleVisits = 0;
            var previous = brain.State;
            for (var t = 0f; t < 30f; t += 0.02f) {
                brain.PlayerInZone = true;
                brain.Tick(0.02f, 62f, 67f, LegX);
                if (brain.State == SpiderState.Stab)
                    brain.TipArrived();
                if (brain.State == SpiderState.Idle && previous == SpiderState.Retract)
                    idleVisits++;
                previous = brain.State;
            }

            Assert.GreaterOrEqual(idleVisits, 2);
        }

        [Test]
        public void ResumesAttackingAfterThePlayerLeavesAndComesBack() {
            var brain = Create();
            Assert.GreaterOrEqual(CountAttacks(brain, 10f, true), 1);
            CountAttacks(brain, 15f, false);

            Assert.GreaterOrEqual(CountAttacks(brain, 15f, true), 1);
        }
    }
}

namespace LDY.Tests {
    using LDY.Spider;

    public class LifeMotionTests {
        private static LifeTuning Tuning => new LifeTuning {
            SwayAmplitudeX = 0.12f, SwayPeriodX = 4.3f, BreathAmplitudeY = 0.08f, BreathPeriodY = 2.6f, MaxOffset = 0.3f,
            ToeLiftHeight = 0.18f, ToeLiftPeriod = 2.8f, ToePeriodSpread = 0.6f, ToeLiftDuration = 0.45f,
            RestepMin = 3f, RestepMax = 6f, RestepShift = 0.5f, LookLeanDegrees = 4f, LookRange = 14f,
            CrouchDepth = 0.25f, SpringHeight = 0.2f, SpringRiseTime = 0.1f, SpringDecayTime = 0.35f
        };

        [Test]
        public void IdleSwayStaysWithinTheAmplitudes() {
            for (var t = 0f; t < 30f; t += 0.05f) {
                var offset = LifeMotion.Idle(t, Tuning);
                Assert.LessOrEqual(System.Math.Abs(offset.X), 0.12f + 1e-4f);
                Assert.LessOrEqual(System.Math.Abs(offset.Y), 0.08f + 1e-4f);
            }
        }

        [Test]
        public void ClampKeepsTheBodyWithinTheLimit() {
            var clamped = LifeMotion.Clamp(new Vec2(0.9f, -0.9f), 0.3f);
            Assert.AreEqual(0.3f, clamped.X, 1e-5f);
            Assert.AreEqual(-0.3f, clamped.Y, 1e-5f);
        }

        [Test]
        public void CrouchesDuringTelegraphAndSpringsUpOnStab() {
            var t = Tuning;
            Assert.AreEqual(0f, LifeMotion.AttackY(SpiderState.Telegraph, 0f, 0f, t), 1e-5f);
            Assert.AreEqual(-0.25f, LifeMotion.AttackY(SpiderState.Telegraph, 1f, 1.35f, t), 1e-5f);
            Assert.AreEqual(-0.25f, LifeMotion.AttackY(SpiderState.Stab, 0f, 0f, t), 1e-5f);
            Assert.AreEqual(0.2f, LifeMotion.AttackY(SpiderState.Stab, 1f, 0.1f, t), 1e-4f);
            Assert.AreEqual(0.2f, LifeMotion.AttackY(SpiderState.Stuck, 0f, 0f, t), 1e-5f);
            Assert.AreEqual(0f, LifeMotion.AttackY(SpiderState.Stuck, 1f, 1f, t), 1e-5f);
            Assert.AreEqual(0f, LifeMotion.AttackY(SpiderState.Idle, 0f, 0f, t), 1e-5f);
        }

        [Test]
        public void ToeLiftHappensOnlyBrieflyAndDiffersPerLeg() {
            var t = Tuning;
            var lifted0 = 0;
            var lifted1 = 0;
            for (var time = 0f; time < 12f; time += 0.02f) {
                var a = LifeMotion.ToeLift(time, 0, t);
                var b = LifeMotion.ToeLift(time, 1, t);
                Assert.LessOrEqual(a, 0.18f + 1e-4f);
                if (a > 0f) lifted0++;
                if (b > 0f) lifted1++;
            }

            Assert.Greater(lifted0, 0);
            Assert.Greater(lifted1, 0);
            Assert.Less(lifted0, 12f / 0.02f * 0.3f);
            Assert.AreNotEqual(lifted0, lifted1);
        }

        [Test]
        public void LooksTowardThePlayerMoreWhenCloser() {
            var near = LifeMotion.LookLean(65f, 67f, 14f, 4f);
            var far = LifeMotion.LookLean(55f, 67f, 14f, 4f);
            Assert.Greater(near, 0f); // 플레이어가 왼쪽이면 반시계(+)
            Assert.Greater(near, far);
            Assert.AreEqual(-near, LifeMotion.LookLean(69f, 67f, 14f, 4f), 1e-5f);
            Assert.AreEqual(0f, LifeMotion.LookLean(40f, 67f, 14f, 4f), 1e-5f);
        }

        [Test]
        public void RestepFiresEveryThreeToSixSeconds() {
            var values = new[] { 0f, 1f, 0.5f };
            var index = 0;
            float Next() => values[index++ % values.Length];
            var clock = new RestepClock(3f, 6f, Next);
            var fires = new System.Collections.Generic.List<float>();
            var time = 0f;
            for (; time < 20f; time += 0.1f)
                if (clock.Step(0.1f, true, Next))
                    fires.Add(time);

            Assert.GreaterOrEqual(fires.Count, 3);
            for (var i = 1; i < fires.Count; i++) {
                Assert.GreaterOrEqual(fires[i] - fires[i - 1], 2.9f);
                Assert.LessOrEqual(fires[i] - fires[i - 1], 6.2f);
            }
        }

        [Test]
        public void RestepNeverFiresWhileInactive() {
            var clock = new RestepClock(3f, 6f, () => 0f);
            for (var i = 0; i < 200; i++)
                Assert.IsFalse(clock.Step(0.1f, false, () => 0f));
        }
    }

    public class ZoneExitGraceTests {
        [Test]
        public void ShortExitDoesNotResetTheWait() {
            var gate = new ZoneEntryGate(0.4f, 0.3f);
            gate.Step(true, 0.5f);
            Assert.IsTrue(gate.Step(false, 0.1f));
            Assert.IsTrue(gate.Step(true, 0.02f));
        }

        [Test]
        public void LongExitResetsTheWait() {
            var gate = new ZoneEntryGate(0.4f, 0.3f);
            gate.Step(true, 0.5f);
            gate.Step(false, 0.35f);
            Assert.IsFalse(gate.Step(true, 0.1f));
        }
    }
}

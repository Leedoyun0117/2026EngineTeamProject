using NUnit.Framework;

namespace LDY.Tests {
    using LDY.Spider;

    public class SpiderPinTests {
        private static readonly float[] LegX = { -0.55f, -0.2f, 0.2f, 0.55f };

        private static SpiderBrain Create(bool pinned) {
            return new SpiderBrain(new SpiderBrainConfig {
                LegCount = 4, AimDuration = 0.4f, TelegraphTime = 1f, LockTime = 0.6f, StuckTime = 2f,
                RetractTime = 1f, Cooldown = 1f, SeversToDefeat = 2, FleeTime = 3f, Standoff = 4.5f,
                ArriveTolerance = 0.3f, Pinned = pinned,
                Reach = new[] {
                    new LegReach(3.5f, 6.5f), new LegReach(2f, 5.5f), new LegReach(2f, 5.5f), new LegReach(3.5f, 6.5f)
                }
            }, () => 0f);
        }

        [Test]
        public void UnpinnedSpiderRepositionsWhenPlayerIsOutOfReach() {
            var brain = Create(false);
            brain.Tick(1f, 100f, 0f, LegX);
            brain.Tick(0.1f, 100f, 0f, LegX);

            Assert.AreEqual(SpiderState.Reposition, brain.State);
        }

        [Test]
        public void PinnedSpiderNeverRepositions() {
            var brain = Create(true);
            for (var i = 0; i < 200; i++) {
                brain.Tick(0.1f, 100f, 0f, LegX);
                Assert.AreNotEqual(SpiderState.Reposition, brain.State);
            }

            Assert.AreEqual(0f, brain.BodyGoalX);
        }

        [Test]
        public void PinnedSpiderStillAttacksPlayerInReach() {
            var brain = Create(true);
            brain.Tick(1f, 4f, 0f, LegX);
            brain.Tick(0.5f, 4f, 0f, LegX);
            brain.Tick(0.1f, 4f, 0f, LegX);

            Assert.AreEqual(SpiderState.Telegraph, brain.State);
        }

        [Test]
        public void PinRuleKeepsBodyAtAnchorAndRemovesRecoil() {
            Assert.AreEqual(3f, PinRule.BodyX(true, 3f, 9f));
            Assert.AreEqual(9f, PinRule.BodyX(false, 3f, 9f));
            Assert.AreEqual(0f, PinRule.Recoil(true, 0.6f));
            Assert.AreEqual(0.6f, PinRule.Recoil(false, 0.6f));
            Assert.IsFalse(PinRule.MayReposition(true));
        }
    }

    public class SpiderTrapKillTests {
        [Test]
        public void BodyContactKillsSpiderOnceAndSnapsTrap() {
            var state = new TrapState();

            Assert.AreEqual(TrapOutcome.KillSpider, state.BodyTouched());
            Assert.AreEqual(TrapPhase.Snapped, state.Phase);
            Assert.AreEqual(TrapOutcome.None, state.BodyTouched());
            Assert.AreEqual(TrapOutcome.None, state.PlayerTouched());
        }

        [Test]
        public void SnappedTrapIgnoresBodyContact() {
            var state = new TrapState();
            state.NeedleTouched();

            Assert.AreEqual(TrapOutcome.None, state.BodyTouched());
        }

        [Test]
        public void SpiderDiesOnlyOnce() {
            var vitality = new SpiderVitality();

            Assert.IsTrue(vitality.TryKill(false));
            Assert.IsTrue(vitality.IsDead);
            Assert.IsFalse(vitality.TryKill(false));
        }

        [Test]
        public void FleeingSpiderCannotBeKilled() {
            var vitality = new SpiderVitality();

            Assert.IsFalse(vitality.CanBeKilled(true));
            Assert.IsFalse(vitality.TryKill(true));
            Assert.IsFalse(vitality.IsDead);
        }

        [Test]
        public void DeathFadeHoldsThenFadesToZero() {
            Assert.AreEqual(1f, DeathFade.Alpha(0.3f, 0.5f, 1f), 1e-4f);
            Assert.AreEqual(0.5f, DeathFade.Alpha(1f, 0.5f, 1f), 1e-4f);
            Assert.AreEqual(0f, DeathFade.Alpha(2f, 0.5f, 1f), 1e-4f);
            Assert.AreEqual(0f, DeathFade.Alpha(0.6f, 0.5f, 0f), 1e-4f);
            Assert.IsFalse(DeathFade.IsDone(1.4f, 0.5f, 1f));
            Assert.IsTrue(DeathFade.IsDone(1.5f, 0.5f, 1f));
        }
    }
}

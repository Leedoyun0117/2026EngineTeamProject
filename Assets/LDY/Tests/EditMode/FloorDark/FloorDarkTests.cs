using LDY.FloorDark;
using NUnit.Framework;

namespace LDY.Tests {
    public class FloorDarkRulesTests {
        [Test]
        public void NoAbilityKeepsEveryFloorDark() {
            for (var floor = 0; floor < 3; floor++)
                Assert.IsFalse(FloorDarkRules.IsLit(3, 1, false, floor));
        }

        [Test]
        public void HoldingLightLightsOnlyTheCurrentFloor() {
            Assert.IsFalse(FloorDarkRules.IsLit(3, 1, true, 0));
            Assert.IsTrue(FloorDarkRules.IsLit(3, 1, true, 1));
            Assert.IsFalse(FloorDarkRules.IsLit(3, 1, true, 2));
        }

        [Test]
        public void OutsideEveryFloorNothingIsLitEvenWithLight() {
            var lit = new bool[3];
            FloorDarkRules.Resolve(3, FloorDarkRules.NoFloor, true, lit);
            CollectionAssert.AreEqual(new[] { false, false, false }, lit);
        }

        [Test]
        public void FloorIndexBeyondTheDataIsIgnored() {
            var lit = new bool[3];
            FloorDarkRules.Resolve(3, 3, true, lit);
            CollectionAssert.AreEqual(new[] { false, false, false }, lit);
        }

        [Test]
        public void FloorCountComesFromTheDataNotTheArray() {
            var lit = new bool[5];
            FloorDarkRules.Resolve(2, 3, true, lit); // 층 수 2라서 3층은 없다
            CollectionAssert.AreEqual(new[] { false, false, false, false, false }, lit);
            FloorDarkRules.Resolve(4, 3, true, lit);
            Assert.IsTrue(lit[3]);
        }

        [Test]
        public void NullArrayIsIgnored() {
            Assert.DoesNotThrow(() => FloorDarkRules.Resolve(3, 0, true, null));
        }
    }

    public class FloorFadeTrackerTests {
        private const float Dark = 0.97f;

        [Test]
        public void FullSwingTakesExactlyTheFadeSeconds() {
            var fade = new FloorFadeTracker(1);
            fade.SetTarget(0, Dark);
            fade.Snap();
            fade.SetTarget(0, 0f);

            for (var i = 0; i < 29; i++) fade.Step(0.01f, Dark, 0.3f);
            Assert.Greater(fade.Alpha(0), 0f);
            fade.Step(0.01f, Dark, 0.3f);
            Assert.AreEqual(0f, fade.Alpha(0), 1e-4f);
            fade.Step(0.01f, Dark, 0.3f); // 부동소수 잔여분은 목표로 고정된다
            Assert.AreEqual(0f, fade.Alpha(0));
            Assert.IsTrue(fade.IsSettled(0));
        }

        [Test]
        public void HalfwayAlphaIsHalfwayThroughTheFade() {
            var fade = new FloorFadeTracker(1);
            fade.SetTarget(0, Dark);
            fade.Snap();
            fade.SetTarget(0, 0f);
            fade.Step(0.15f, Dark, 0.3f);
            Assert.AreEqual(Dark / 2f, fade.Alpha(0), 1e-4f);
        }

        [Test]
        public void ReversingMidFadeContinuesFromTheCurrentAlpha() {
            var fade = new FloorFadeTracker(1);
            fade.SetTarget(0, Dark);
            fade.Snap();
            fade.SetTarget(0, 0f);
            fade.Step(0.15f, Dark, 0.3f);
            var mid = fade.Alpha(0);
            fade.SetTarget(0, Dark);
            fade.Step(0.0f, Dark, 0.3f);
            Assert.AreEqual(mid, fade.Alpha(0), 1e-6f);
            fade.Step(0.15f, Dark, 0.3f);
            Assert.AreEqual(Dark, fade.Alpha(0), 1e-4f);
        }

        [Test]
        public void HugeDeltaStopsAtTheTarget() {
            var fade = new FloorFadeTracker(1);
            fade.SetTarget(0, Dark);
            fade.Snap();
            fade.SetTarget(0, 0f);
            fade.Step(100f, Dark, 0.3f);
            Assert.AreEqual(0f, fade.Alpha(0));
        }

        [Test]
        public void ZeroOrBadDeltaDoesNotMove() {
            var fade = new FloorFadeTracker(1);
            fade.SetTarget(0, Dark);
            fade.Snap();
            fade.SetTarget(0, 0f);
            Assert.IsFalse(fade.Step(0f, Dark, 0.3f));
            Assert.IsFalse(fade.Step(-1f, Dark, 0.3f));
            Assert.IsFalse(fade.Step(float.NaN, Dark, 0.3f));
            Assert.AreEqual(Dark, fade.Alpha(0));
        }

        [Test]
        public void ZeroFadeSecondsIsInstant() {
            var fade = new FloorFadeTracker(1);
            fade.SetTarget(0, Dark);
            fade.Snap();
            fade.SetTarget(0, 0f);
            Assert.IsTrue(fade.Step(0f, Dark, 0f));
            Assert.AreEqual(0f, fade.Alpha(0));
        }

        [Test]
        public void FloorsFadeIndependently() {
            var fade = new FloorFadeTracker(3);
            for (var i = 0; i < 3; i++) fade.SetTarget(i, Dark);
            fade.Snap();
            fade.SetTarget(1, 0f);
            fade.Step(0.3f, Dark, 0.3f);
            Assert.AreEqual(Dark, fade.Alpha(0));
            Assert.AreEqual(0f, fade.Alpha(1), 1e-4f);
            Assert.AreEqual(Dark, fade.Alpha(2));
        }

        [Test]
        public void OutOfRangeFloorsAreHarmless() {
            var fade = new FloorFadeTracker(1);
            Assert.DoesNotThrow(() => fade.SetTarget(5, 1f));
            Assert.AreEqual(0f, fade.Alpha(-1));
            Assert.IsTrue(fade.IsSettled(7));
            Assert.AreEqual(0, new FloorFadeTracker(-3).Count);
        }
    }

    public class FloorDarkModelTests {
        private static FloorDarkModel New(int floors = 3) => new FloorDarkModel(floors, new FloorDarkSettings());

        [Test]
        public void FirstEvaluateSnapsWithoutFading() {
            var model = New();
            model.Evaluate(1, true);
            Assert.AreEqual(0.97f, model.Alpha(0), 1e-6f);
            Assert.AreEqual(0f, model.Alpha(1), 1e-6f);
            Assert.AreEqual(0.97f, model.Alpha(2), 1e-6f);
            Assert.IsTrue(model.IsSettled);
        }

        [Test]
        public void NoAbilityIsAllDarkAtDefaultAlpha() {
            var model = New();
            model.Evaluate(1, false);
            for (var i = 0; i < 3; i++) Assert.AreEqual(FloorDarkSettings.DefaultDarkAlpha, model.Alpha(i), 1e-6f);
        }

        [Test]
        public void PickingUpLightFadesTheCurrentFloorOverTheFadeTime() {
            var model = New();
            model.Evaluate(0, false);
            model.Evaluate(0, true);
            Assert.IsTrue(model.IsLit(0));
            Assert.AreEqual(0.97f, model.Alpha(0), 1e-6f); // 아직 시작 전
            model.Tick(0.15f);
            Assert.AreEqual(0.485f, model.Alpha(0), 1e-3f);
            model.Tick(0.15f);
            Assert.AreEqual(0f, model.Alpha(0), 1e-4f);
            Assert.AreEqual(0.97f, model.Alpha(1), 1e-6f);
        }

        [Test]
        public void MovingFloorsDarkensThePreviousAndClearsTheNext() {
            var model = New();
            model.Evaluate(0, true);
            model.Tick(1f);
            model.Evaluate(1, true);
            model.Tick(0.3f);
            Assert.AreEqual(0.97f, model.Alpha(0), 1e-4f);
            Assert.AreEqual(0f, model.Alpha(1), 1e-4f);
        }

        [Test]
        public void SwappingAbilityDarkensEveryFloorAgain() {
            var model = New();
            model.Evaluate(2, true);
            model.Tick(1f);
            Assert.AreEqual(0f, model.Alpha(2), 1e-6f);
            model.Evaluate(2, false);
            model.Tick(0.3f);
            for (var i = 0; i < 3; i++) Assert.AreEqual(0.97f, model.Alpha(i), 1e-4f);
        }

        [Test]
        public void LosingThePlayerDarkensEverything() {
            var model = New();
            model.Evaluate(1, true);
            model.Evaluate(FloorDarkRules.NoFloor, false);
            model.Tick(1f);
            for (var i = 0; i < 3; i++) Assert.AreEqual(0.97f, model.Alpha(i), 1e-4f);
        }

        [Test]
        public void ReprimeSnapsToTheNewStateInsteadOfFading() {
            var model = New();
            model.Evaluate(0, true);
            model.Tick(1f);
            model.Reprime();
            model.Evaluate(0, false);
            Assert.AreEqual(0.97f, model.Alpha(0), 1e-6f);
        }

        [Test]
        public void ChangedReportsOnlyWhileMoving() {
            var model = New();
            model.Evaluate(0, true);
            Assert.IsFalse(model.Tick(0.1f));
            model.Evaluate(0, false);
            Assert.IsFalse(model.Tick(0f));
            Assert.IsTrue(model.Tick(0.1f));
        }

        [Test]
        public void SettingsAreSanitized() {
            var settings = new FloorDarkSettings { darkAlpha = 2f, litAlpha = -1f, fadeSeconds = float.NaN };
            Assert.AreEqual(1f, settings.SafeDarkAlpha);
            Assert.AreEqual(0f, settings.SafeLitAlpha);
            Assert.AreEqual(0f, settings.SafeFadeSeconds);
            var model = new FloorDarkModel(1, settings);
            model.Evaluate(0, true);
            model.Evaluate(0, false);
            model.Tick(0f);
            Assert.AreEqual(1f, model.Alpha(0)); // 페이드 0초 = 즉시
        }

        [Test]
        public void ZeroFloorsAreHarmless() {
            var model = New(0);
            Assert.DoesNotThrow(() => model.Evaluate(0, true));
            Assert.DoesNotThrow(() => model.Tick(0.1f));
            Assert.AreEqual(0, model.FloorCount);
        }
    }
}

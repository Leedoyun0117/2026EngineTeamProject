using LDY.Flow.Core;
using NUnit.Framework;

namespace LDY.Tests.Flow {
    public class StageScenePartsTests {
        private static StageSceneParts Make(string id = "1-1", int huds = 1, int[] wallpapers = null, bool fit = true,
            bool colorOk = true, bool camera = true) =>
            new StageSceneParts(true, true, 1, id, camera, huds, wallpapers ?? new[] { 1 }, fit, colorOk);

        [Test]
        public void CompleteSceneNeedsNothing() {
            var parts = Make();
            CollectionAssert.IsEmpty(parts.Fillable(1));
            CollectionAssert.IsEmpty(parts.Problems(1));
            CollectionAssert.IsEmpty(parts.ManualFixes("1-1"));
        }

        [Test]
        public void MissingEverythingFillableIsListed() {
            var parts = Make("2-3", 0, new int[0], true, false);

            CollectionAssert.AreEqual(
                new[] { StageSceneParts.Names.Wallpaper, StageSceneParts.Names.Hud, StageSceneParts.Names.CameraColor },
                parts.Fillable(2));
            CollectionAssert.IsEmpty(parts.ManualFixes("2-3"));
        }

        [TestCase(new[] { 1 }, true, 2)]
        [TestCase(new[] { 2, 2 }, true, 2)]
        [TestCase(new[] { 0 }, true, 3)]
        [TestCase(new[] { 3 }, false, 3)]
        public void WrongWorldDuplicateOrNotFitScreenWallpaperIsRefilled(int[] worlds, bool fit, int world) {
            var parts = Make(wallpapers: worlds, fit: fit);

            CollectionAssert.Contains(parts.Fillable(world), StageSceneParts.Names.Wallpaper);
            CollectionAssert.IsNotEmpty(parts.Problems(world));
        }

        [Test]
        public void RightWorldWallpaperIsLeftAlone() {
            CollectionAssert.IsEmpty(Make("3-1", wallpapers: new[] { 3 }).Fillable(3));
        }

        [Test]
        public void CameraColorIsNotFillableWithoutCamera() {
            var parts = Make(camera: false, colorOk: false);

            CollectionAssert.DoesNotContain(parts.Fillable(1), StageSceneParts.Names.CameraColor);
            CollectionAssert.Contains(parts.ManualFixes("1-1"), "Main Camera");
        }

        [Test]
        public void DuplicateHudFailsVerificationAndIsManual() {
            var parts = Make(huds: 2);

            CollectionAssert.DoesNotContain(parts.Fillable(1), StageSceneParts.Names.Hud);
            CollectionAssert.Contains(parts.Problems(1), "HUD 2개");
            CollectionAssert.Contains(parts.ManualFixes("1-1"), "HUD 중복 2개");
        }

        [Test]
        public void PlacementPartsAreManualFixes() {
            var parts = new StageSceneParts(false, false, 0, "", false, 1, new[] { 1 }, true, true);

            CollectionAssert.AreEqual(new[] { "PlayerStart", "Player", "StageGoal", "StageRoot", "Main Camera" },
                parts.ManualFixes("1-3"));
        }

        [Test]
        public void WrongRootIdIsReported() {
            StringAssert.Contains("1-4≠1-3", Make("1-4").ManualFixes("1-3")[0]);
        }
    }
}

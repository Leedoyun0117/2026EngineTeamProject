using LDY.Flow.Core;
using NUnit.Framework;

namespace LDY.Tests.Flow {
    public class StageScenePartsTests {
        private static StageSceneParts Full(string id) => new StageSceneParts(true, true, 1, id, true, true, true);

        [Test]
        public void CompleteSceneNeedsNothing() {
            CollectionAssert.IsEmpty(Full("1-1").Fillable());
            CollectionAssert.IsEmpty(Full("1-1").ManualFixes("1-1"));
        }

        [Test]
        public void MissingHudAndWallpaperAreFillable() {
            var parts = new StageSceneParts(true, true, 1, "1-2", true, false, false);

            CollectionAssert.AreEqual(new[] { StageSceneParts.Names.Hud, StageSceneParts.Names.Wallpaper }, parts.Fillable());
            CollectionAssert.IsEmpty(parts.ManualFixes("1-2"));
        }

        [Test]
        public void PlacementPartsAreManualFixes() {
            var parts = new StageSceneParts(false, false, 0, "", false, true, true);

            CollectionAssert.AreEqual(new[] { "PlayerStart", "Player", "StageGoal", "StageRoot", "Main Camera" },
                parts.ManualFixes("1-3"));
        }

        [Test]
        public void WrongRootIdIsReported() {
            StringAssert.Contains("1-4≠1-3", Full("1-4").ManualFixes("1-3")[0]);
        }
    }
}

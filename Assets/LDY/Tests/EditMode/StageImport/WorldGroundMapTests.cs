using LDY.StageImport.Core;
using NUnit.Framework;

namespace LDY.Tests {
    public sealed class WorldGroundMapTests {
        [TestCase("1-1", 1, "Assets/LDY/Tiles/Stage1/Stage1_Ground.asset")]
        [TestCase("2-3", 2, "Assets/LDY/Tiles/Stage2/Stage2_Ground.asset")]
        [TestCase("3-5", 3, "Assets/LDY/Tiles/Stage3/Stage3_Ground.asset")]
        public void KnownWorld_MapsToItsGround(string mapId, int world, string path) {
            Assert.AreEqual(path, WorldGroundMap.PathForMapId(mapId, out var w, out var fellBack));
            Assert.AreEqual(world, w);
            Assert.IsFalse(fellBack);
        }

        [Test]
        public void UnknownWorld_FallsBackToStage1_AndFlagsWarning() {
            Assert.AreEqual("Assets/LDY/Tiles/Stage1/Stage1_Ground.asset",
                WorldGroundMap.PathForMapId("9-1", out var w, out var fellBack));
            Assert.AreEqual(9, w);
            Assert.IsTrue(fellBack);
        }

        [Test]
        public void UnparsableId_FallsBackToStage1_AndFlagsWarning() {
            Assert.AreEqual("Assets/LDY/Tiles/Stage1/Stage1_Ground.asset",
                WorldGroundMap.PathForMapId("Tutorial", out var w, out var fellBack));
            Assert.AreEqual(WorldGroundMap.FallbackWorld, w);
            Assert.IsTrue(fellBack);
        }
    }
}

using System.Collections.Generic;
using LDY.Stage;
using LDY.StageImport.Core;

namespace LDY.StageImportEditor {
    internal readonly struct SeedPrefab {
        public SeedPrefab(string key, ClusterMode cluster, params string[] candidates) {
            Key = key;
            Cluster = cluster;
            Candidates = candidates;
        }

        public string Key { get; }
        public ClusterMode Cluster { get; }
        public IReadOnlyList<string> Candidates { get; }
    }

    // 대응표 최초 생성 기본값. 앞 후보부터 존재하는 프리팹 사용
    internal static class WorldMapSeed {
        private const string MainObj = "Assets/Main/02.Prefabs/Obj/";
        private const string MainSkill = "Assets/Main/02.Prefabs/SkillBlock/";
        private const string MainUi = "Assets/Main/02.Prefabs/UI/";
        private const string LdyStage1 = "Assets/LDY/Prefabs/Stage1/";
        public const string BoxKey = "box";

        public static readonly IReadOnlyList<(string key, TileLayerKind layer)> TileKeys = new[] {
            (ToolKeys.Ground, TileLayerKind.Ground),
            (ToolKeys.Platform, TileLayerKind.Platform),
            (ToolKeys.Spike, TileLayerKind.Hazard),
            ("invisible", TileLayerKind.Invisible)
        };

        public static IEnumerable<SeedPrefab> Prefabs(int world) {
            // 월드별 상자 Variant(WorldBoxMap) 우선, 없으면 구 원본
            var box = WorldBoxMap.PathFor(world, out _);
            yield return world == 2
                ? new SeedPrefab(BoxKey, ClusterMode.PerCell, box, MainObj + "BoxStage2.prefab", MainObj + "Box.prefab")
                : new SeedPrefab(BoxKey, ClusterMode.PerCell, box, MainObj + "Box.prefab", LdyStage1 + "Stage1_BoxCdCase.prefab");
            yield return new SeedPrefab("cut", ClusterMode.PerCell, MainSkill + "CuttingBlock.prefab",
                LdyStage1 + "Stage1_CutBlock.prefab");
            yield return new SeedPrefab("ghost", ClusterMode.Connected4, MainSkill + "OpacityBlock.prefab",
                LdyStage1 + "Stage1_GhostBlock.prefab");
            yield return new SeedPrefab(ToolKeys.GhostHidden, ClusterMode.Connected4, MainSkill + "OpacityBlock.prefab",
                LdyStage1 + "Stage1_GhostBlock.prefab");
            yield return new SeedPrefab("mov_h", ClusterMode.StretchHorizontal, MainObj + "Stage1_MovingPlatformH.prefab");
            yield return new SeedPrefab("mov_v", ClusterMode.StretchHorizontal, MainObj + "Stage1_MovingPlatformV.prefab");
            yield return new SeedPrefab(ToolKeys.Goal, ClusterMode.PerCell, MainObj + "Stage1_GoalMusicFile.prefab",
                LdyStage1 + "Stage1_GoalMusicFile.prefab");
            if (world == 2)
                yield return new SeedPrefab(CustomBlockSeed.PistonName, ClusterMode.Connected4, CustomBlockSeed.PistonPrefab);
        }

        public static SeedPrefab Pickup(string ability, string catalogPrefabName) {
            var key = ToolKeys.AbsorbPrefix + ability;
            return string.IsNullOrEmpty(catalogPrefabName)
                ? new SeedPrefab(key, ClusterMode.PerCell)
                : new SeedPrefab(key, ClusterMode.PerCell, MainUi + catalogPrefabName + ".prefab",
                    LdyStage1 + catalogPrefabName + ".prefab");
        }
    }
}

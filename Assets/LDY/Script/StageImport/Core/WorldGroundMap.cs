using System.Collections.Generic;

namespace LDY.StageImport.Core {
    // 월드별 지형 그림 변경은 여기만
    // 표에 없는 월드는 1월드 지형으로 대체 + fellBack=true(호출 쪽이 경고)
    public static class WorldGroundMap {
        public const int FallbackWorld = 1;

        private static readonly IReadOnlyDictionary<int, string> Paths = new Dictionary<int, string> {
            { 1, "Assets/LDY/Tiles/Stage1/Stage1_Ground.asset" },
            { 2, "Assets/LDY/Tiles/Stage2/Stage2_Ground.asset" },
            { 3, "Assets/LDY/Tiles/Stage3/Stage3_Ground.asset" },
        };

        public static string PathFor(int world, out bool fellBack) {
            fellBack = !Paths.ContainsKey(world);
            return Paths[fellBack ? FallbackWorld : world];
        }

        // 월드 번호는 기존 StageNameId 규칙 재사용
        public static string PathForMapId(string mapId, out int world, out bool fellBack) {
            if (!StageNameId.TryParse(mapId, out world, out _)) {
                world = FallbackWorld;
                fellBack = true;
                return Paths[FallbackWorld];
            }

            return PathFor(world, out fellBack);
        }
    }
}

using System.Collections.Generic;

namespace LDY.StageImport.Core {
    // 월드 번호 → 지형(Ground) 룰타일 에셋 경로. 월드별 지형 그림을 바꿀 때 여기만 고친다.
    // 표에 없는 월드는 1월드 지형으로 대체하고 fellBack=true로 알린다(호출한 쪽이 경고를 남긴다).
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

        // 맵 id/이름("2-3")에서 월드 번호를 읽는 기존 규칙(StageNameId)을 그대로 쓴다.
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

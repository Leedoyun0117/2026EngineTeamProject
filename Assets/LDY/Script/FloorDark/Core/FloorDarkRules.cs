namespace LDY.FloorDark {
    // 층 번호·능력 보유만 입력(Unity 의존 없음)
    public static class FloorDarkRules {
        // 층 밖·플레이어 없음 등
        public const int NoFloor = -1;

        // 밝기 능력 보유 + 플레이어가 선 층일 때만 밝음, 나머지는 전부 어둠
        public static bool IsLit(int floorCount, int currentFloor, bool holdsLight, int floor) =>
            holdsLight && floor >= 0 && floor < floorCount && floor == currentFloor;

        // 층 수는 lit.Length가 아니라 floorCount(데이터) 기준
        public static void Resolve(int floorCount, int currentFloor, bool holdsLight, bool[] lit) {
            if (lit == null) return;
            for (var i = 0; i < lit.Length; i++)
                lit[i] = IsLit(floorCount, currentFloor, holdsLight, i);
        }
    }
}

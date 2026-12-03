namespace LDY.FloorDark {
    // 어느 층이 밝아지는지 정하는 규칙. 층 번호와 능력 보유만 입력으로 받는다(Unity 없음).
    public static class FloorDarkRules {
        // 어느 층 구간에도 서 있지 않다(층 밖, 플레이어 없음 등).
        public const int NoFloor = -1;

        // 밝기 능력을 들고 있고, 플레이어가 서 있는 층일 때만 그 층이 밝다. 나머지는 모두 어둡다.
        public static bool IsLit(int floorCount, int currentFloor, bool holdsLight, int floor) =>
            holdsLight && floor >= 0 && floor < floorCount && floor == currentFloor;

        // lit[i]에 층 i의 밝음 여부를 채운다. 층 수는 lit.Length가 아니라 floorCount(데이터)로 정한다.
        public static void Resolve(int floorCount, int currentFloor, bool holdsLight, bool[] lit) {
            if (lit == null) return;
            for (var i = 0; i < lit.Length; i++)
                lit[i] = IsLit(floorCount, currentFloor, holdsLight, i);
        }
    }
}

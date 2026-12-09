namespace LDY.PlayerMerge {
    public static class PlayerPrefabPaths {
        // 경로는 Final 한 곳에서만 결정. LegacyShared는 병합 출처·교체 대상 판별용
        public const string Final = "Assets/prefab/PlayerMerged.prefab";
        public const string LegacyShared = "Assets/prefab/Player.prefab";
        public const string Copy = "Assets/prefab/PlayerCopy.prefab";
        public const string Jibin = "Assets/JJB/Prefab/Player.prefab";
        public const string Hty = "Assets/Main/02.Prefabs/Player/Player.prefab";
        public const string HtyCopy = "Assets/Main/02.Prefabs/Player/PlayerCopy.prefab";
        public const string DiffReport = "Assets/LDY/Debug/player_prefab_diff.md";
    }

    public static class PlayerArt {
        public const float PixelsPerUnit = 40f;
        public const int StageSortingOrder = 6;
    }
}

namespace LDY.PistonEditor {
    internal static class PistonPaths {
        public const string Prefab = "Assets/LDY/Prefab/Objects/Piston_LDY.prefab";
        public const string DataFolder = "Assets/LDY/Data/Piston";
        public const string Art = DataFolder + "/PistonArt.asset";
        public const string Settings = DataFolder + "/PistonSettings_Default.asset";
        public const string HeadBaked = DataFolder + "/Piston_Head.asset";
        public const string RodBaked = DataFolder + "/Piston_Rod.asset";
        public const string TestScene = "Assets/LDY/Scenes/PistonTest.unity";

        public const string ArtFolder = "Assets/LDY/Sprites/stage2_piston";
        public const string HeadArt = ArtFolder + "/piston_head.aseprite";
        public const string RodArt = ArtFolder + "/piston_rod.aseprite";
        public const string MountArt = ArtFolder + "/piston_mount.aseprite";
        public const string MountBaked = DataFolder + "/Piston_Mount.asset";

        // 아트가 생기기 전에 넣던 임시 그림. 이 그림이 남아 있으면 새 아트로 바꾼다.
        public const string LegacyTileset = "Assets/LDY/Sprites/stage2_explorer_objects/stage2_explorer_objects/tileset_stage2.png";
        public const string FloorSprite = "Assets/LDY/Sprites/Square.png";

        public const string GroundLayer = "Ground";
    }
}

namespace LDY.StageImport.Core {
    // 월드 오브젝트 표가 쓰는 경로. 그림 폴더 이름은 프로젝트에 들어온 그대로("stage3_recycle_objects (1)" 포함).
    public static class WorldObjectPaths {
        public const string VariantFolder = "Assets/LDY/Prefab/Objects";
        public const string BaseFolder = VariantFolder + "/Base";
        public const string AnimationFolder = VariantFolder + "/Animations";

        public const string MainObj = "Assets/Main/02.Prefabs/Obj/";
        public const string Hes = "Assets/HES/prefab/";
        public const string MainBox = MainObj + "Box.prefab";
        public const string MainBoxStage2 = MainObj + "BoxStage2.prefab";

        public const string Art1 = "Assets/LDY/Sprites/stage1_music_objects/stage1_music_objects/";
        public const string Art2 = "Assets/LDY/Sprites/stage2_explorer_objects/stage2_explorer_objects/";
        public const string Art3 = "Assets/LDY/Sprites/stage3_recycle_objects (1)/stage3_recycle_objects/";

        public static string Variant(string name, int world) => $"{VariantFolder}/{name}Stage{world}_LDY.prefab";
        public static string NewBase(string name) => $"{BaseFolder}/{name}_LDY.prefab";
    }
}

using System.Collections.Generic;

namespace LDY.BackgroundEditor {
    public static class WallpaperPaths {
        public const string ArtFolder = "Assets/LDY/Art/stage_wallpapers_tiled";
        public const string PrefabFolder = "Assets/LDY/Prefab/Background";
        public const string ImportedSceneFolder = "Assets/LDY/Scenes/Imported";
        public const string OwnSceneRoot = "Assets/LDY/";
        public const float PixelsPerUnit = 40f;

        public static readonly IReadOnlyList<int> Worlds = new[] { 1, 2, 3 };

        public static string PatternTexture(int world) => $"{ArtFolder}/w{world}_pattern.png";
        public static string FloatTexture(int world) => $"{ArtFolder}/w{world}_float.png";
        public static string Prefab(int world) => $"{PrefabFolder}/Stage{world}_Wallpaper.prefab";
    }
}

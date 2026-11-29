using UnityEditor;
using UnityEngine;

namespace LDY.BackgroundEditor {
    // 바탕화면 텍스처 임포트 설정. 처음 한 번만 적용하고 userData에 표시를 남긴다.
    // 표시가 있는 텍스처는 다시 돌려도 건드리지 않는다(사람이 고친 설정 유지).
    internal sealed class WallpaperArtImporter {
        private const string Marker = "LDY.Wallpaper.Import.v1";

        public void ImportAll(BackgroundBuildLog log) {
            foreach (var world in WallpaperPaths.Worlds) {
                Configure(WallpaperPaths.PatternTexture(world), log);
                Configure(WallpaperPaths.FloatTexture(world), log);
            }
        }

        private static void Configure(string path, BackgroundBuildLog log) {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) {
                log.Warn("텍스처 없음 " + path);
                return;
            }

            if (importer.userData == Marker) {
                log.Info("유지 " + path + " (이미 설정됨)");
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            importer.SetTextureSettings(settings);

            importer.spritePixelsPerUnit = WallpaperPaths.PixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.userData = Marker;
            importer.SaveAndReimport();
            log.Info("임포트 설정 " + path);
        }
    }
}

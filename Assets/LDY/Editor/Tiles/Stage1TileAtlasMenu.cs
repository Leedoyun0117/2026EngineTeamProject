using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace LDY.TilesEditor {
    /// <summary>
    /// 1스테이지 지형 타일 이음매(텍스처 블리딩) 대비용 Sprite Atlas 생성 메뉴.
    /// 수동 실행 전용. 이미 아틀라스가 있으면 아무것도 하지 않고 로그만 남긴다.
    /// 되돌리기: 생성된 Stage1Tiles.spriteatlasv2 (+ .meta) 를 삭제.
    /// </summary>
    public static class Stage1TileAtlasMenu {
        const string MenuPath = "LDY/Tiles/Create Stage1 Tile Atlas";
        const string AtlasDir = "Assets/LDY/Tiles/Stage1";
        // 프로젝트가 Sprite Atlas V2 모드이므로 V2 확장자를 쓴다 (SpriteAtlasAsset.Save 요구사항).
        const string AtlasPathV2 = AtlasDir + "/Stage1Tiles.spriteatlasv2";
        const string AtlasPathV1 = AtlasDir + "/Stage1Tiles.spriteatlas";

        static readonly string[] SourcePaths = {
            "Assets/LDY/Sprites/tileset_stage1.aseprite",                                                          // 2c51...
            "Assets/LDY/Sprites/stage1_music_objects/stage1_music_objects/tileset_stage1.aseprite",                // 57d5...
            "Assets/LDY/Sprites/stage1_music_objects/stage1_music_objects/tileset_stage1.png",                     // a61f...
        };

        [MenuItem(MenuPath)]
        public static void Create() {
            if (AssetDatabase.LoadMainAssetAtPath(AtlasPathV2) != null || AssetDatabase.LoadMainAssetAtPath(AtlasPathV1) != null) {
                Debug.Log("[Stage1TileAtlas] 이미 존재함 — 아무것도 하지 않음: " + AtlasPathV2);
                return;
            }

            string mode = EditorSettings.spritePackerMode.ToString();
            if (!mode.Contains("V2")) {
                Debug.LogError("[Stage1TileAtlas] Sprite Packer Mode가 V2가 아님(" + mode + "). 중단.");
                return;
            }

            var sprites = new List<Object>();
            foreach (string path in SourcePaths) {
                var found = AssetDatabase.LoadAllAssetRepresentationsAtPath(path).OfType<Sprite>().ToArray();
                if (found.Length == 0) {
                    Debug.LogError("[Stage1TileAtlas] 스프라이트를 찾지 못함: " + path + " — 중단(아틀라스 미생성).");
                    return;
                }
                sprites.AddRange(found);
                Debug.Log("[Stage1TileAtlas] " + path + " → 스프라이트 " + found.Length + "개");
            }

            var atlas = new SpriteAtlasAsset();
            atlas.SetIncludeInBuild(true);
            atlas.Add(sprites.ToArray());
            SpriteAtlasAsset.Save(atlas, AtlasPathV2);
            AssetDatabase.ImportAsset(AtlasPathV2, ImportAssetOptions.ForceSynchronousImport);

            var importer = AssetImporter.GetAtPath(AtlasPathV2) as SpriteAtlasImporter;
            if (importer == null) {
                Debug.LogError("[Stage1TileAtlas] SpriteAtlasImporter를 가져오지 못함: " + AtlasPathV2);
                return;
            }

            importer.packingSettings = new SpriteAtlasPackingSettings {
                padding = 4,
                enableRotation = false,
                enableTightPacking = false,
                enableAlphaDilation = false,
                blockOffset = 1,
            };
            importer.textureSettings = new SpriteAtlasTextureSettings {
                readable = false,
                generateMipMaps = false,
                sRGB = true,
                filterMode = FilterMode.Point,
                anisoLevel = 1,
            };
            var platform = importer.GetPlatformSettings("DefaultTexturePlatform");
            platform.name = "DefaultTexturePlatform";
            platform.overridden = false;
            platform.textureCompression = TextureImporterCompression.Uncompressed;
            platform.maxTextureSize = 2048;
            importer.SetPlatformSettings(platform);
            importer.SaveAndReimport();

            Debug.Log("[Stage1TileAtlas] 생성 완료: " + AtlasPathV2 + " (스프라이트 " + sprites.Count + "개). 되돌리기: 이 파일과 .meta 삭제.");
        }
    }
}

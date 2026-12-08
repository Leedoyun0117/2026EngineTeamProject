using System.Collections.Generic;

namespace LDY.StageImport.Core {
    // 바탕 원본 프리팹 + 그림
    public readonly struct WorldBoxSpec {
        public WorldBoxSpec(int world, string variantPath, string basePath, string artPath, string spriteName) {
            World = world;
            VariantPath = variantPath;
            BasePath = basePath;
            ArtPath = artPath;
            SpriteName = spriteName;
        }

        public int World { get; }
        public string VariantPath { get; }
        public string BasePath { get; }
        public string ArtPath { get; }
        public string SpriteName { get; }

        // 전 월드 상자 공통: 1×1 콜라이더, 중심은 상자 원점. 그림 여백 무관하게 칸에 맞춤
        public float ColliderSize => WorldBoxMap.ColliderSize;
    }

    // 표는 WorldObjectMap의 상자 칸(첫 항목)을 읽음. 상자 그림 변경은 WorldObjectMap에서
    // 표에 없는 월드는 2월드 상자로 대체 + fellBack=true(호출 쪽이 경고)
    public static class WorldBoxMap {
        public const int FallbackWorld = 2;
        public const string VariantFolder = WorldObjectPaths.VariantFolder;
        public const string MainBox = WorldObjectPaths.MainBox;
        public const string MainBoxStage2 = WorldObjectPaths.MainBoxStage2;
        public const float ColliderSize = 1f;

        // LDY/Objects/Apply Box Art Import Settings(SpritePpuMenu.BoxArts)와 경로 일치해야 함
        public const string DocumentArt = WorldObjectPaths.Art2 + "document_box.aseprite";
        public const string TrashArt = WorldObjectPaths.Art3 + "trash_box.aseprite";

        private static readonly IReadOnlyDictionary<int, WorldBoxSpec> Specs = Build();

        // 대응표 "box" 기본값 프리팹들. 이 값이면 월드 Variant로 올려도 되고, 그 외는 직접 지정한 값으로 간주
        public static readonly IReadOnlyList<string> PlaceholderPrefabs = new[] {
            MainBox, MainBoxStage2, "Assets/LDY/Prefabs/Stage1/Stage1_BoxCdCase.prefab"
        };

        public static readonly IReadOnlyList<string> OriginalPrefabs = new[] { MainBox, MainBoxStage2 };

        public static IEnumerable<WorldBoxSpec> All => Specs.Values;

        public static WorldBoxSpec SpecFor(int world, out bool fellBack) {
            fellBack = !Specs.ContainsKey(world);
            return Specs[fellBack ? FallbackWorld : world];
        }

        public static string PathFor(int world, out bool fellBack) => SpecFor(world, out fellBack).VariantPath;

        public static string PathForMapId(string mapId, out int world, out bool fellBack) {
            if (!StageNameId.TryParse(mapId, out world, out _)) {
                world = FallbackWorld;
                fellBack = true;
                return Specs[FallbackWorld].VariantPath;
            }

            return PathFor(world, out fellBack);
        }

        public static bool IsPlaceholder(string prefabPath) =>
            string.IsNullOrEmpty(prefabPath) || Contains(PlaceholderPrefabs, prefabPath);

        public static bool IsOriginal(string prefabPath) =>
            !string.IsNullOrEmpty(prefabPath) && Contains(OriginalPrefabs, prefabPath);

        private static IReadOnlyDictionary<int, WorldBoxSpec> Build() {
            var specs = new SortedDictionary<int, WorldBoxSpec>();
            foreach (var cell in WorldObjectMap.OfKind(WorldObjectKind.Box)) {
                var art = cell.Parts[0];
                specs[cell.World] = new WorldBoxSpec(cell.World, cell.VariantPath, cell.BasePath, art.ArtPath, art.SpriteName);
            }

            return specs;
        }

        private static bool Contains(IReadOnlyList<string> list, string value) {
            foreach (var item in list) if (item == value) return true;
            return false;
        }
    }
}

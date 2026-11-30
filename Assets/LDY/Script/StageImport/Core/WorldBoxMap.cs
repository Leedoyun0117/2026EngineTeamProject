using System.Collections.Generic;

namespace LDY.StageImport.Core {
    // 월드 하나의 상자 Variant: 어떤 원본 프리팹을 바탕으로, 어떤 그림을 쓰는지.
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

        // 모든 월드 상자는 한 칸(1×1 유닛) 콜라이더, 중심은 상자 원점. 그림 여백과 상관없이 칸에 맞춘다.
        public float ColliderSize => WorldBoxMap.ColliderSize;
    }

    // 월드 번호 → 상자 프리팹(LDY Variant). 월드별 상자 그림을 바꿀 때 여기만 고친다 (WorldGroundMap과 같은 방식).
    // 표에 없는 월드는 2월드 상자로 대체하고 fellBack=true로 알린다(호출한 쪽이 경고를 남긴다).
    public static class WorldBoxMap {
        public const int FallbackWorld = 2;
        public const string VariantFolder = "Assets/LDY/Prefab/Objects";
        public const string MainBox = "Assets/Main/02.Prefabs/Obj/Box.prefab";
        public const string MainBoxStage2 = "Assets/Main/02.Prefabs/Obj/BoxStage2.prefab";
        public const float ColliderSize = 1f;
        private const string CdCaseArt = "Assets/LDY/Sprites/stage1_music_objects/stage1_music_objects/box_cd_case.aseprite";
        // 두 경로는 LDY/Objects/Apply Box Art Import Settings(SpritePpuMenu.BoxArts)와 같아야 한다.
        public const string DocumentArt = "Assets/LDY/Sprites/stage2_explorer_objects/stage2_explorer_objects/document_box.aseprite";
        public const string TrashArt = "Assets/LDY/Sprites/stage3_recycle_objects (1)/stage3_recycle_objects/trash_box.aseprite";

        // 월드1·3은 지금 쓰는 Main/Box(밀기·PushBlock 태그·Ground 레이어)를, 월드2는 Main/BoxStage2를 바탕으로 한다.
        private static readonly IReadOnlyDictionary<int, WorldBoxSpec> Specs = new Dictionary<int, WorldBoxSpec> {
            { 1, new WorldBoxSpec(1, VariantFolder + "/BoxStage1_LDY.prefab", MainBox, CdCaseArt, "box_cd_case") },
            { 2, new WorldBoxSpec(2, VariantFolder + "/BoxStage2_LDY.prefab", MainBoxStage2, DocumentArt, "document_box") },
            { 3, new WorldBoxSpec(3, VariantFolder + "/BoxStage3_LDY.prefab", MainBox, TrashArt, "trash_box") },
        };

        // 대응표 "box" 항목에 기본값으로 들어가 있던 프리팹들. 이 값이면 월드 Variant로 올려도 되고, 그 밖의 값은 직접 지정한 것으로 본다.
        public static readonly IReadOnlyList<string> PlaceholderPrefabs = new[] {
            MainBox, MainBoxStage2, "Assets/LDY/Prefabs/Stage1/Stage1_BoxCdCase.prefab"
        };

        // 씬에서 월드 Variant로 바꿀 원본 상자.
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

        private static bool Contains(IReadOnlyList<string> list, string value) {
            foreach (var item in list) if (item == value) return true;
            return false;
        }
    }

    // 칸 중심 맞춤 계산. 임포터(PrefabAligner.Center)와 Snap 메뉴가 같이 쓴다. 칸은 정수 격자, 칸 (n,m)의 중심은 (n+0.5, m+0.5).
    public static class CellAlign {
        public const float Tolerance = 0.001f;

        // 그림 범위 중심을 칸 중심에 맞출 때의 transform 좌표. boundsOffset = 그림 범위 중심 - transform 위치(피벗이 만드는 차이).
        public static float PivotFor(float cellCenter, float boundsOffset) => cellCenter - boundsOffset;

        // 좌표가 들어 있는 칸의 중심.
        public static float CellCenterOf(float v) => (float)System.Math.Floor(v) + 0.5f;

        public static bool IsCentered(float v) => System.Math.Abs(v - CellCenterOf(v)) <= Tolerance;
    }

    public enum SnapKind { AlreadyCentered, Move, Unexpected }

    public readonly struct SnapPlan {
        public SnapPlan(SnapKind kind, float targetX, float targetY, float dx, float dy) {
            Kind = kind;
            TargetX = targetX;
            TargetY = targetY;
            Dx = dx;
            Dy = dy;
        }

        public SnapKind Kind { get; }
        public float TargetX { get; }
        public float TargetY { get; }
        public float Dx { get; }
        public float Dy { get; }
    }

    // 월드2 상자 위치 보정. 예전 Main/BoxStage2 그림(PPU 100, 35×40px, 피벗 Bottom)은 그림 중심이 transform보다 (+0.005, +0.2) 위에 있어
    // 임포터가 transform을 (n+0.495, m+0.3)에 놓았다. 지금 그림은 피벗 Center라 transform이 칸 중심이어야 한다.
    // 예상 이동량(+0.005, +0.2)과 다른 것은 옮기지 않고 Unexpected로 알린다.
    public static class World2BoxSnap {
        public const int World = 2;
        public const float ExpectedDx = 0.005f;
        public const float ExpectedDy = 0.2f;

        public static SnapPlan Plan(float x, float y) {
            float tx = CellAlign.CellCenterOf(x), ty = CellAlign.CellCenterOf(y);
            float dx = tx - x, dy = ty - y;
            if (CellAlign.IsCentered(x) && CellAlign.IsCentered(y)) return new SnapPlan(SnapKind.AlreadyCentered, tx, ty, dx, dy);
            bool expected = System.Math.Abs(dx - ExpectedDx) <= CellAlign.Tolerance && System.Math.Abs(dy - ExpectedDy) <= CellAlign.Tolerance;
            return new SnapPlan(expected ? SnapKind.Move : SnapKind.Unexpected, tx, ty, dx, dy);
        }
    }

    // 씬 안 프리팹 인스턴스 교체(원본 → Variant) 전후 개수 검증. 씬/에셋과 무관한 순수 함수.
    // 통과 조건: Variant를 불러왔고, 교체 후 원본 0개, Variant = 교체 전 Variant + 교체 전 원본.
    public static class InstanceRebindCheck {
        public static GroundSwapResult Verify(bool variantLoaded, int originalBefore, int variantBefore, int originalAfter, int variantAfter) {
            if (!variantLoaded) return new GroundSwapResult(false, "Variant 프리팹을 불러오지 못함 (null/파괴됨)");
            int expected = variantBefore + originalBefore;
            if (originalAfter != 0)
                return new GroundSwapResult(false, $"교체 후 원본 인스턴스가 남음: 기대 0, 실제 {originalAfter}");
            if (variantAfter != expected)
                return new GroundSwapResult(false, $"교체 후 Variant 인스턴스 수 불일치: 기대 {expected} (기존 {variantBefore} + 교체 {originalBefore}), 실제 {variantAfter}");
            return new GroundSwapResult(true, null);
        }
    }
}

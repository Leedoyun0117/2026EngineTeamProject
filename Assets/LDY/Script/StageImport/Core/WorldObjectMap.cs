using System.Collections.Generic;
using static LDY.StageImport.Core.WorldObjectPaths;

namespace LDY.StageImport.Core {
    // 종류 × 월드 → Variant(바탕 프리팹, 그림, 콜라이더, 피벗). 월드별 그림 변경은 여기만
    // 그림 없는 칸은 빈칸(원본 유지). 예정 경로에 그림 넣고 메뉴 재실행하면 연결됨
    public static class WorldObjectMap {
        private const ArtPivot Center = ArtPivot.Center;
        private const ArtPivot Bottom = ArtPivot.Bottom;

        private static readonly WorldObjectKindInfo[] Kinds = {
            new WorldObjectKindInfo(WorldObjectKind.Box, "상자", null),
            new WorldObjectKindInfo(WorldObjectKind.SignalBlock, "신호가 가면 사라지는 블록", null, "신호가 가면 사라지는 블록"),
            new WorldObjectKindInfo(WorldObjectKind.BoxButton, "상자로만 누를 수 있는 버튼", NewBase("BoxButton"), "상자로만 누를 수 있는 버튼"),
            new WorldObjectKindInfo(WorldObjectKind.Elevator, "엘리베이터", null, "엘레베이터"),
            new WorldObjectKindInfo(WorldObjectKind.FakeBlock, "가짜 블록", null, "가짜 블록"),
            new WorldObjectKindInfo(WorldObjectKind.RealBlock, "진짜 블록", null, "진짜 블록"),
            new WorldObjectKindInfo(WorldObjectKind.LrEnemy, "좌우 적", null, "좌우 적"),
            new WorldObjectKindInfo(WorldObjectKind.DarkOnlyBlock, "어두울 때만 보이는 블록", NewBase("DarkOnlyBlock"), "어두울때만 보이는 블록"),
            new WorldObjectKindInfo(WorldObjectKind.Lever, "레버 / 스위치", null, "레버", "스위치"),
            // 문·버튼 문은 같은 HES StandardDoor·그림이고 기본 색만 다름. 씬에선 custom 묶음 이름으로 구분
            Tinted(new WorldObjectKindInfo(WorldObjectKind.Door, "문", null, "문"), DoorToolColor),
            Tinted(new WorldObjectKindInfo(WorldObjectKind.ButtonDoor, "버튼 문", null, "버튼 문"), ButtonDoorToolColor),
            // 툴에선 영역("신호가 가면 나타남")으로 칠함. Fill Imported Areas가 칸마다 배치
            new WorldObjectKindInfo(WorldObjectKind.AppearBlock, "신호가 가면 나타나는 블록", null, "신호가 가면 나타남", "신호가 가면 나타나는 블록")
        };

        // ---- 종류 기본 색: 툴 팔레트 원색을 흰색 쪽으로 TintLighten만큼 섞음(그림 명암 유지). 색은 여기서만 정의 ----
        public const float TintLighten = 0.55f;
        public const string DoorToolColor = "#ff00f7";        // "문" (분홍)
        public const string ButtonDoorToolColor = "#4f8a5b";  // "버튼 문" (초록)

        // 40×40 그림 기준, 픽셀
        public static readonly ArtBorder DoorBorder = new ArtBorder(left: 4, right: 8, top: 10, bottom: 4);

        private static readonly WorldObjectCell[] Cells = {
            // 월드1·3은 Main/Box(밀기·PushBlock 태그·Ground 레이어), 월드2는 Main/BoxStage2 바탕
            Cell(WorldObjectKind.Box, 1, MainBox, PlaceAnchor.Center,
                new WorldPartSpec("", Art1 + "box_cd_case.aseprite", Center, PartFit.OneCell, spriteName: "box_cd_case")),
            Cell(WorldObjectKind.Box, 2, MainBoxStage2, PlaceAnchor.Center,
                new WorldPartSpec("", Art2 + "document_box.aseprite", Center, PartFit.OneCell, spriteName: "document_box")),
            Cell(WorldObjectKind.Box, 3, MainBox, PlaceAnchor.Center,
                new WorldPartSpec("", Art3 + "trash_box.aseprite", Center, PartFit.OneCell, spriteName: "trash_box")),

            // 신호 블록: HES Receiver가 SetActive로 토글 → 정지 그림 "on"(disappear/appear는 스크립트가 재생 안 함)
            Cell(WorldObjectKind.SignalBlock, 1, Hes + "SwitchToInvisibleDoor.prefab", PlaceAnchor.Center,
                new WorldPartSpec("", Art1 + "signal_block.aseprite", Center, PartFit.ArtBounds, stillTag: "on")),
            Cell(WorldObjectKind.SignalBlock, 2, Hes + "SwitchToInvisibleDoor.prefab", PlaceAnchor.Center,
                new WorldPartSpec("", Art2 + "tree_row_block.aseprite", Center, PartFit.ArtBounds, stillTag: "on")),
            Cell(WorldObjectKind.SignalBlock, 3, Hes + "SwitchToInvisibleDoor.prefab", PlaceAnchor.Center,
                new WorldPartSpec("", Art3 + "signal_block.aseprite", Center, PartFit.ArtBounds, stillTag: "on")),

            // 나타나는 블록: SignalRelay가 켬. 월드 1·3은 신호 블록과 같은 "on", 월드 2는 진한 새 그림 tree_row_block_dark(태그 on/disappear/off/appear)의 "on"
            Cell(WorldObjectKind.AppearBlock, 1, AreaFillRules.AppearDoorPrefab, PlaceAnchor.Center,
                new WorldPartSpec("", Art1 + "signal_block.aseprite", Center, PartFit.ArtBounds, stillTag: "on")),
            Cell(WorldObjectKind.AppearBlock, 2, AreaFillRules.AppearDoorPrefab, PlaceAnchor.Center,
                new WorldPartSpec("", Art2 + "tree_row_block_dark.aseprite", Center, PartFit.ArtBounds, stillTag: "on")),
            Cell(WorldObjectKind.AppearBlock, 3, AreaFillRules.AppearDoorPrefab, PlaceAnchor.Center,
                new WorldPartSpec("", Art3 + "signal_block.aseprite", Center, PartFit.ArtBounds, stillTag: "on")),

            // 상자 버튼: 원본 프리팹이 없어 LDY 바탕(ButtonBox + 트리거) 생성. ButtonBox는 자기 그림을 안 바꿔서 idle 반복만
            Cell(WorldObjectKind.BoxButton, 2, NewBase("BoxButton"), PlaceAnchor.Bottom,
                new WorldPartSpec("", Art2 + "drop_zone.aseprite", Bottom, PartFit.ArtBounds, loopTag: "idle")),
            Cell(WorldObjectKind.BoxButton, 3, NewBase("BoxButton"), PlaceAnchor.Bottom,
                new WorldPartSpec("", Art3 + "box_button.aseprite", Bottom, PartFit.ArtBounds, loopTag: "idle")),

            // 엘리베이터: Elevator는 DOTween 이동만. 발판 = 스크롤 막대(윗면 높이 유지), 호출 스위치 = 위 화살표
            Cell(WorldObjectKind.Elevator, 2, Hes + "Elevator.prefab", PlaceAnchor.Center,
                new WorldPartSpec("platform", Art2 + "scroll_thumb.aseprite", Bottom, PartFit.TileOriginalWidth, spriteName: "scroll_thumb"),
                new WorldPartSpec("Switch", Art2 + "scroll_arrow_up.aseprite", Center, PartFit.ArtBounds, stillTag: "idle")),

            // 가짜/진짜 블록: Block은 그림을 안 바꿈 → 정지 "dark"(둘이 같아 보여야 퍼즐 성립)
            Cell(WorldObjectKind.FakeBlock, 3, Hes + "FakeBlock.prefab", PlaceAnchor.Center,
                new WorldPartSpec("", Art3 + "fake_block.aseprite", Center, PartFit.ArtBounds, stillTag: "dark")),
            Cell(WorldObjectKind.RealBlock, 3, Hes + "RealBlock.prefab", PlaceAnchor.Center,
                new WorldPartSpec("", Art3 + "real_block.aseprite", Center, PartFit.ArtBounds, stillTag: "dark")),

            // 좌우 적: LRMoveEnemy는 걷기만 → walk 반복. 몸이 1×2 캡슐 → 1×0.6으로 줄어서 감지 위치를 발 기준으로 옮김
            // 툴 col=hazard라 닿으면 죽는 트리거 추가(LRMoveEnemy엔 사망 처리 없음)
            Hazardous(Cell(WorldObjectKind.LrEnemy, 2, Hes + "Enemy/LREnemy.prefab", PlaceAnchor.Bottom,
                new WorldPartSpec("", Art2 + "bug_enemy.aseprite", Bottom, PartFit.ArtBounds, loopTag: "walk", values: new[] {
                    new ComponentValue("LRMoveEnemy", "isGroundPos", 0.8f, -0.1f),
                    new ComponentValue("LRMoveEnemy", "cantMoveDetectPos", 0.8f, 0.3f),
                    new ComponentValue("LRMoveEnemy", "cantMoveSize", 0.1f, 0.4f)
                }))),

            // 어두울 때만 보이는 블록: LDY 바탕(DarkOnlyBlock + 콜라이더). 빛에 숨기는 연결은 HTY 반전 옵션 나오면
            Cell(WorldObjectKind.DarkOnlyBlock, 3, NewBase("DarkOnlyBlock"), PlaceAnchor.Center,
                new WorldPartSpec("", Art3 + "dark_only_block.aseprite", Center, PartFit.ArtBounds, loopTag: "idle")),

            // 레버: Switch는 문만 토글하고 자기 그림은 안 바꿈 → 정지 "off"(on 태그 미사용)
            Cell(WorldObjectKind.Lever, 2, Hes + "Switch.prefab", PlaceAnchor.Center,
                new WorldPartSpec("", Art2 + "lever.aseprite", Center, PartFit.ArtBounds, stillTag: "off")),
            Cell(WorldObjectKind.Lever, 3, Hes + "Switch.prefab", PlaceAnchor.Center,
                new WorldPartSpec("", Art3 + "lever.aseprite", Center, PartFit.ArtBounds, stillTag: "off")),

            // 문·버튼 문: 40×40 9-슬라이스 한 장을 Tiled(Continuous)로 씬마다 다른 크기(1×5, 1×2, 9×1)에 늘림
            // 스케일 1, 피벗 가운데(씬 문이 묶음 중심에 있어서 Tiled 범위가 묶음을 그대로 덮음)
            Cell(WorldObjectKind.Door, 2, Hes + "StandardDoor.prefab", PlaceAnchor.Center, DoorPart(Art2)),
            Cell(WorldObjectKind.Door, 3, Hes + "StandardDoor.prefab", PlaceAnchor.Center, DoorPart(Art3)),
            Cell(WorldObjectKind.ButtonDoor, 2, Hes + "StandardDoor.prefab", PlaceAnchor.Center, DoorPart(Art2)),
            Cell(WorldObjectKind.ButtonDoor, 3, Hes + "StandardDoor.prefab", PlaceAnchor.Center, DoorPart(Art3))
        };

        private static WorldPartSpec DoorPart(string folder) =>
            new WorldPartSpec("", folder + "door.aseprite", Center, PartFit.TiledKeepSceneSize) { Border = DoorBorder };

        private static WorldObjectKindInfo Tinted(WorldObjectKindInfo info, string toolColor) {
            info.ToolColor = toolColor;
            info.Tint = TintColor.Lighten(toolColor, TintLighten);
            return info;
        }

        public static IReadOnlyList<WorldObjectCell> All => Cells;
        public static IReadOnlyList<WorldObjectKindInfo> KindInfos => Kinds;

        public static WorldObjectKindInfo Info(WorldObjectKind kind) {
            foreach (var info in Kinds)
                if (info.Kind == kind)
                    return info;
            return null;
        }

        public static IEnumerable<WorldObjectCell> OfKind(WorldObjectKind kind) {
            foreach (var cell in Cells)
                if (cell.Kind == kind)
                    yield return cell;
        }

        public static bool TryGet(WorldObjectKind kind, int world, out WorldObjectCell cell) {
            foreach (var c in Cells) {
                if (c.Kind != kind || c.World != world) continue;
                cell = c;
                return true;
            }

            cell = null;
            return false;
        }

        // 이 월드에서 이 프리팹을 바탕으로 쓰는 칸(팀원 원본 → 월드 Variant)
        // 같은 바탕 종류가 여럿(문·버튼 문)이면 customName으로 선택. 이름이 다른 종류 것이거나 이름 없이 여럿이면 선택 불가
        public static bool TryByBase(string basePath, int world, out WorldObjectCell cell) => TryByBase(basePath, world, null, out cell);

        public static bool TryByBase(string basePath, int world, string customName, out WorldObjectCell cell) {
            cell = null;
            if (string.IsNullOrEmpty(basePath)) return false;
            var candidates = new List<WorldObjectCell>();
            foreach (var c in Cells)
                if (c.World == world && c.BasePath == basePath)
                    candidates.Add(c);
            if (candidates.Count == 0) return false;

            if (!string.IsNullOrEmpty(customName) && TryKindByCustomName(customName, out var named)) {
                cell = candidates.Find(c => c.Kind == named);
                return cell != null;
            }

            if (candidates.Count == 1) cell = candidates[0];
            return cell != null;
        }

        // 공백·물음표·대소문자 무시
        public static bool TryKindByCustomName(string name, out WorldObjectKind kind) {
            var key = CustomNames.Normalize(name);
            foreach (var info in Kinds)
            foreach (var custom in info.CustomNames)
                if (key.Length > 0 && CustomNames.Normalize(custom) == key) {
                    kind = info.Kind;
                    return true;
                }

            kind = default;
            return false;
        }

        private static WorldObjectCell Cell(WorldObjectKind kind, int world, string basePath, PlaceAnchor anchor, params WorldPartSpec[] parts) =>
            new WorldObjectCell(kind, world, Variant(kind.ToString(), world), basePath, anchor, parts);

        private static WorldObjectCell Hazardous(WorldObjectCell cell) {
            cell.Hazard = true;
            return cell;
        }
    }
}

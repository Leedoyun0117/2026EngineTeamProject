using System.Collections.Generic;
using static LDY.StageImport.Core.WorldObjectPaths;

namespace LDY.StageImport.Core {
    // 오브젝트 종류 × 월드 → Variant(바탕 프리팹, 그림, 콜라이더, 피벗) 표. 월드별 그림을 바꿀 때 여기만 고친다.
    // 그림 파일이 없는 칸은 빈칸(원본 유지)이고, 예정 경로에 그림을 넣은 뒤 메뉴를 다시 실행하면 연결된다.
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
            // 문과 버튼 문은 같은 HES StandardDoor·같은 그림을 쓰고 기본 색만 다르다. 씬에서는 custom 묶음 이름으로 가른다.
            Tinted(new WorldObjectKindInfo(WorldObjectKind.Door, "문", null, "문"), DoorToolColor),
            Tinted(new WorldObjectKindInfo(WorldObjectKind.ButtonDoor, "버튼 문", null, "버튼 문"), ButtonDoorToolColor),
            // 툴에서는 영역("신호가 가면 나타남")으로 칠한다. Fill Imported Areas가 칸마다 하나씩 놓는다.
            new WorldObjectKindInfo(WorldObjectKind.AppearBlock, "신호가 가면 나타나는 블록", null, "신호가 가면 나타남", "신호가 가면 나타나는 블록")
        };

        // ---- 종류 기본 색: 툴 팔레트 원색을 흰색 쪽으로 TintLighten만큼 섞은 값(그림 명암이 살도록). 색은 여기 한 곳에서만 정한다. ----
        public const float TintLighten = 0.55f;
        public const string DoorToolColor = "#ff00f7";        // "문" (분홍)
        public const string ButtonDoorToolColor = "#4f8a5b";  // "버튼 문" (초록)

        // 문 9-슬라이스 테두리(40×40 그림 기준, 픽셀).
        public static readonly ArtBorder DoorBorder = new ArtBorder(left: 4, right: 8, top: 10, bottom: 4);

        private static readonly WorldObjectCell[] Cells = {
            // 상자(첫 항목). 월드1·3은 Main/Box(밀기·PushBlock 태그·Ground 레이어), 월드2는 Main/BoxStage2를 바탕으로.
            Cell(WorldObjectKind.Box, 1, MainBox, PlaceAnchor.Center,
                new WorldPartSpec("", Art1 + "box_cd_case.aseprite", Center, PartFit.OneCell, spriteName: "box_cd_case")),
            Cell(WorldObjectKind.Box, 2, MainBoxStage2, PlaceAnchor.Center,
                new WorldPartSpec("", Art2 + "document_box.aseprite", Center, PartFit.OneCell, spriteName: "document_box")),
            Cell(WorldObjectKind.Box, 3, MainBox, PlaceAnchor.Center,
                new WorldPartSpec("", Art3 + "trash_box.aseprite", Center, PartFit.OneCell, spriteName: "trash_box")),

            // 신호 블록: HES Receiver가 SetActive로 끄고 켠다 → 정지 그림 "on". (disappear/appear는 스크립트가 재생하지 않음)
            Cell(WorldObjectKind.SignalBlock, 1, Hes + "SwitchToInvisibleDoor.prefab", PlaceAnchor.Center,
                new WorldPartSpec("", Art1 + "signal_block.aseprite", Center, PartFit.ArtBounds, stillTag: "on")),
            Cell(WorldObjectKind.SignalBlock, 2, Hes + "SwitchToInvisibleDoor.prefab", PlaceAnchor.Center,
                new WorldPartSpec("", Art2 + "tree_row_block.aseprite", Center, PartFit.ArtBounds, stillTag: "on")),
            Cell(WorldObjectKind.SignalBlock, 3, Hes + "SwitchToInvisibleDoor.prefab", PlaceAnchor.Center,
                new WorldPartSpec("", Art3 + "signal_block.aseprite", Center, PartFit.ArtBounds, stillTag: "on")),

            // 나타나는 블록: 신호 중계(SignalRelay)가 켠다. 월드 1·3은 신호 블록과 같은 그림 "on", 월드 2는 진한 새 그림 tree_row_block_dark(태그 on/disappear/off/appear)의 "on".
            Cell(WorldObjectKind.AppearBlock, 1, AreaFillRules.AppearDoorPrefab, PlaceAnchor.Center,
                new WorldPartSpec("", Art1 + "signal_block.aseprite", Center, PartFit.ArtBounds, stillTag: "on")),
            Cell(WorldObjectKind.AppearBlock, 2, AreaFillRules.AppearDoorPrefab, PlaceAnchor.Center,
                new WorldPartSpec("", Art2 + "tree_row_block_dark.aseprite", Center, PartFit.ArtBounds, stillTag: "on")),
            Cell(WorldObjectKind.AppearBlock, 3, AreaFillRules.AppearDoorPrefab, PlaceAnchor.Center,
                new WorldPartSpec("", Art3 + "signal_block.aseprite", Center, PartFit.ArtBounds, stillTag: "on")),

            // 상자 버튼: 원본 프리팹이 없어 LDY 바탕(ButtonBox + 트리거)을 만든다. ButtonBox는 자기 그림을 바꾸지 않음 → idle 반복만.
            Cell(WorldObjectKind.BoxButton, 2, NewBase("BoxButton"), PlaceAnchor.Bottom,
                new WorldPartSpec("", Art2 + "drop_zone.aseprite", Bottom, PartFit.ArtBounds, loopTag: "idle")),
            Cell(WorldObjectKind.BoxButton, 3, NewBase("BoxButton"), PlaceAnchor.Bottom,
                new WorldPartSpec("", Art3 + "box_button.aseprite", Bottom, PartFit.ArtBounds, loopTag: "idle")),

            // 엘리베이터: Elevator는 DOTween으로 옮기기만 한다. 발판 = 스크롤 막대(윗면 높이 유지), 호출 스위치 = 위 화살표.
            Cell(WorldObjectKind.Elevator, 2, Hes + "Elevator.prefab", PlaceAnchor.Center,
                new WorldPartSpec("platform", Art2 + "scroll_thumb.aseprite", Bottom, PartFit.TileOriginalWidth, spriteName: "scroll_thumb"),
                new WorldPartSpec("Switch", Art2 + "scroll_arrow_up.aseprite", Center, PartFit.ArtBounds, stillTag: "idle")),

            // 가짜/진짜 블록: Block은 그림을 바꾸지 않는다 → 정지 그림 "dark"(둘이 같아 보여야 퍼즐이 된다).
            Cell(WorldObjectKind.FakeBlock, 3, Hes + "FakeBlock.prefab", PlaceAnchor.Center,
                new WorldPartSpec("", Art3 + "fake_block.aseprite", Center, PartFit.ArtBounds, stillTag: "dark")),
            Cell(WorldObjectKind.RealBlock, 3, Hes + "RealBlock.prefab", PlaceAnchor.Center,
                new WorldPartSpec("", Art3 + "real_block.aseprite", Center, PartFit.ArtBounds, stillTag: "dark")),

            // 좌우 적: LRMoveEnemy는 걷기만 한다 → walk 반복. 몸이 1×2 캡슐에서 1×0.6으로 줄어 감지 위치를 발 기준 그대로 옮긴다.
            // 툴 col=hazard라 닿으면 죽는 트리거를 더한다(LRMoveEnemy에는 죽이는 기능이 없음).
            Hazardous(Cell(WorldObjectKind.LrEnemy, 2, Hes + "Enemy/LREnemy.prefab", PlaceAnchor.Bottom,
                new WorldPartSpec("", Art2 + "bug_enemy.aseprite", Bottom, PartFit.ArtBounds, loopTag: "walk", values: new[] {
                    new ComponentValue("LRMoveEnemy", "isGroundPos", 0.8f, -0.1f),
                    new ComponentValue("LRMoveEnemy", "cantMoveDetectPos", 0.8f, 0.3f),
                    new ComponentValue("LRMoveEnemy", "cantMoveSize", 0.1f, 0.4f)
                }))),

            // 어두울 때만 보이는 블록: LDY 바탕(DarkOnlyBlock + 콜라이더). 빛에 닿으면 숨기는 연결은 HTY 반전 옵션이 나오면.
            Cell(WorldObjectKind.DarkOnlyBlock, 3, NewBase("DarkOnlyBlock"), PlaceAnchor.Center,
                new WorldPartSpec("", Art3 + "dark_only_block.aseprite", Center, PartFit.ArtBounds, loopTag: "idle")),

            // 레버: Switch는 문만 켜고 끄고 자기 그림은 바꾸지 않는다 → 정지 "off"(on 태그는 아직 안 씀).
            Cell(WorldObjectKind.Lever, 2, Hes + "Switch.prefab", PlaceAnchor.Center,
                new WorldPartSpec("", Art2 + "lever.aseprite", Center, PartFit.ArtBounds, stillTag: "off")),
            Cell(WorldObjectKind.Lever, 3, Hes + "Switch.prefab", PlaceAnchor.Center,
                new WorldPartSpec("", Art3 + "lever.aseprite", Center, PartFit.ArtBounds, stillTag: "off")),

            // 문·버튼 문: 40×40 9-슬라이스 한 장을 Tiled(Continuous)로 씬마다 다른 크기(1×5, 1×2, 9×1)에 늘린다.
            // 스케일 1, 피벗 가운데(씬의 문은 묶음 중심에 놓여 있어 Tiled 범위가 그 묶음을 그대로 덮는다).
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

        // 이 월드에서 이 프리팹을 바탕으로 삼는 칸(팀원 원본 → 월드 Variant).
        // 같은 바탕을 쓰는 종류가 여럿이면(문·버튼 문) customName으로 고른다. 이름이 다른 종류 것이거나 이름 없이 여럿이면 못 고른다.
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

        // custom 대응표 이름(공백·물음표·대소문자 무시)으로 종류를 찾는다.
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

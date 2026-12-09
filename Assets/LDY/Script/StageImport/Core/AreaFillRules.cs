using System;
using System.Collections.Generic;
using System.Linq;

namespace LDY.StageImport.Core {
    // 툴의 이름 붙은 영역(Imported Areas 아래 "{이름}_Area_{N}")을 무엇으로 채울지
    public enum AreaFillKind {
        None,

        // HES SwitchToVisibleDoor 그림(신호 블록과 같은 그림). 칸마다 하나. 묶은 부모를 꺼 두고 스위치·버튼 door로 켬
        AppearDoor,

        // HES SwitchToInvisibleDoor(신호 블록). 칸마다 하나. 묶은 부모를 켜 두고 스위치·버튼 door로 끔
        DisappearDoor,

        // HES StandardDoor(월드 ButtonDoor Variant 우선). 영역 덮는 사각형마다 하나, 사각형 크기로 Tiled
        ButtonDoor,

        // HES Blind(닿으면 검은 가림막이 걷힘). 영역 덮는 사각형마다 하나, 사각형 크기로
        Blind
    }

    public static class AreaFillRules {
        public const string AppearDoorPrefab = WorldObjectPaths.Hes + "SwitchToVisibleDoor.prefab";
        public const string DisappearDoorPrefab = WorldObjectPaths.Hes + "SwitchToInvisibleDoor.prefab";
        public const string BlindPrefab = WorldObjectPaths.Hes + "Blind.prefab";
        public const string ButtonDoorPrefab = WorldObjectPaths.Hes + "StandardDoor.prefab";

        // 이 부모를 스위치·버튼 door 필드에 넣음
        public const string GroupPrefix = "SignalGroup_";

        // 재실행 시 이 이름으로 기존 배치를 찾음
        public const string PiecePrefix = "AreaFill_";
        private const string AreaSuffix = "_Area_";

        // 공백·물음표·대소문자 무시. "사라짐"은 현재 툴에 영역이 없지만 생기면 같은 규칙
        private static readonly (string name, AreaFillKind kind)[] Names = {
            ("신호가 가면 나타남", AreaFillKind.AppearDoor),
            ("신호가 가면 나타나는 블록", AreaFillKind.AppearDoor),
            ("신호가 가면 사라짐", AreaFillKind.DisappearDoor),
            ("신호가 가면 사라지는 블록", AreaFillKind.DisappearDoor),
            ("버튼문 테스트 열림", AreaFillKind.ButtonDoor),
            ("올라가면 보이는 영역", AreaFillKind.Blind)
        };

        // 접미사 없으면 그대로(어둠·탭 영역, 이름표 글자)
        public static string AreaNameOf(string objectName) {
            if (string.IsNullOrEmpty(objectName)) return "";
            var at = objectName.LastIndexOf(AreaSuffix, StringComparison.Ordinal);
            if (at <= 0) return objectName;
            var tail = objectName.Substring(at + AreaSuffix.Length);
            return tail.Length > 0 && tail.All(char.IsDigit) ? objectName.Substring(0, at) : objectName;
        }

        // 영역 오브젝트 이름·StageArea.Label 둘 다 허용
        public static AreaFillKind KindFor(string name) {
            var key = CustomNames.Normalize(AreaNameOf(name));
            if (key.Length == 0) return AreaFillKind.None;
            foreach (var (entry, kind) in Names)
                if (CustomNames.Normalize(entry) == key)
                    return kind;
            return AreaFillKind.None;
        }

        public static string PrefabPathFor(AreaFillKind kind) {
            switch (kind) {
                case AreaFillKind.AppearDoor: return AppearDoorPrefab;
                case AreaFillKind.DisappearDoor: return DisappearDoorPrefab;
                case AreaFillKind.ButtonDoor: return ButtonDoorPrefab;
                case AreaFillKind.Blind: return BlindPrefab;
                default: return null;
            }
        }

        // SignalGroup_{영역 오브젝트 이름} 부모 아래로 묶어 스위치·버튼 door에 연결하는 종류
        // (예전엔 HES Receiver 목록 방식이었으나 버튼·스위치가 Receiver를 안 건드려서 door 필드 방식으로 변경)
        public static bool UsesSignalGroup(AreaFillKind kind) =>
            kind == AreaFillKind.AppearDoor || kind == AreaFillKind.DisappearDoor || kind == AreaFillKind.ButtonDoor;

        // 나타남만 꺼 두고 사라짐·버튼 문은 켜 둠(버튼·스위치가 끔)
        public static bool StartsActive(AreaFillKind kind) => kind != AreaFillKind.AppearDoor;

        public static string GroupName(string markerName) => GroupPrefix + markerName;

        // 신호 블록은 칸마다 1x1(아래 행·왼쪽부터), 버튼 문·Blind는 영역 덮는 비겹침 사각형마다 하나
        // Blind를 경계 사각형 하나로 늘리면 L자 영역에서 영역 밖 칸까지 가려서 안 씀
        public static List<GridRect> Pieces(AreaFillKind kind, IReadOnlyCollection<GridPoint> cells) {
            var distinct = new HashSet<GridPoint>(cells ?? new GridPoint[0]).ToList();
            switch (kind) {
                case AreaFillKind.AppearDoor:
                case AreaFillKind.DisappearDoor:
                    return distinct.OrderBy(p => p.Y).ThenBy(p => p.X).Select(GridRect.Cell).ToList();
                case AreaFillKind.ButtonDoor:
                case AreaFillKind.Blind:
                    return RectCover.Cover(distinct);
                default:
                    return new List<GridRect>();
            }
        }

        // 겹치는 칸은 한 번만
        public static List<GridPoint> CellsOf(IEnumerable<GridRect> rects) {
            var set = new HashSet<GridPoint>();
            var list = new List<GridPoint>();
            foreach (var r in rects)
            for (var y = r.Y; y < r.Y + r.Height; y++)
            for (var x = r.X; x < r.X + r.Width; x++) {
                var p = new GridPoint(x, y);
                if (set.Add(p)) list.Add(p);
            }

            return list;
        }

        // 같은 자리면 재실행해도 같은 이름 → 중복 감지용
        public static string PieceName(AreaFillKind kind, GridRect rect) =>
            $"{PiecePrefix}{kind}_{rect.X}_{rect.Y}_{rect.Width}x{rect.Height}";

        public static bool IsPieceName(string name) => name != null && name.StartsWith(PiecePrefix, StringComparison.Ordinal);

        // 신규 / 유지 / 삭제(계획에 없는 옛 AreaFill_ 자식, 같은 이름 둘째부터) 분류
        public static AreaFillDiff Diff(IEnumerable<string> existingChildNames, IEnumerable<string> plannedNames) {
            var planned = plannedNames.Distinct().ToList();
            var seen = new HashSet<string>();
            var keep = new List<string>();
            var remove = new List<string>();
            foreach (var name in existingChildNames.Where(IsPieceName)) {
                if (planned.Contains(name) && seen.Add(name)) keep.Add(name);
                else remove.Add(name);
            }

            return new AreaFillDiff(planned.Where(n => !seen.Contains(n)).ToList(), keep, remove);
        }
    }

    public sealed class AreaFillDiff {
        public AreaFillDiff(IReadOnlyList<string> create, IReadOnlyList<string> keep, IReadOnlyList<string> remove) {
            Create = create;
            Keep = keep;
            Remove = remove;
        }

        public IReadOnlyList<string> Create { get; }
        public IReadOnlyList<string> Keep { get; }

        // 같은 이름이 둘이면 두 번째가 여기 들어감
        public IReadOnlyList<string> Remove { get; }
    }
}

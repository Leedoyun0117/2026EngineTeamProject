using System;
using System.Collections.Generic;
using System.Linq;

namespace LDY.StageImport.Core {
    // 툴의 이름 붙은 영역(Imported Areas 아래 "{이름}_Area_{N}")을 무엇으로 채우는가.
    public enum AreaFillKind {
        None,

        // HES SwitchToVisibleDoor 그림(신호 블록과 같은 그림). 칸마다 하나. 묶은 부모를 꺼 두고 스위치·버튼 door로 켠다.
        AppearDoor,

        // HES SwitchToInvisibleDoor(신호 블록). 칸마다 하나. 묶은 부모를 켜 두고 스위치·버튼 door로 끈다.
        DisappearDoor,

        // HES StandardDoor(월드 ButtonDoor Variant가 있으면 그것). 영역을 덮는 사각형마다 하나, 사각형 크기로 늘린다(Tiled).
        ButtonDoor,

        // HES Blind(닿으면 검은 가림막이 걷힌다). 영역을 덮는 사각형마다 하나, 사각형 크기로 늘린다.
        Blind
    }

    public static class AreaFillRules {
        public const string AppearDoorPrefab = WorldObjectPaths.Hes + "SwitchToVisibleDoor.prefab";
        public const string DisappearDoorPrefab = WorldObjectPaths.Hes + "SwitchToInvisibleDoor.prefab";
        public const string BlindPrefab = WorldObjectPaths.Hes + "Blind.prefab";
        public const string ButtonDoorPrefab = WorldObjectPaths.Hes + "StandardDoor.prefab";

        // 신호 블록·버튼 문을 묶는 부모 이름 머리. 이 부모를 스위치·버튼의 door 필드에 넣는다.
        public const string GroupPrefix = "SignalGroup_";

        // 채운 오브젝트 이름 머리. 다시 실행할 때 이 이름으로 이미 놓은 것을 찾는다.
        public const string PiecePrefix = "AreaFill_";
        private const string AreaSuffix = "_Area_";

        // 툴 영역 이름(공백·물음표·대소문자 무시) → 채울 것. "사라짐"은 지금 툴에 영역으로 없지만 생기면 같은 규칙.
        private static readonly (string name, AreaFillKind kind)[] Names = {
            ("신호가 가면 나타남", AreaFillKind.AppearDoor),
            ("신호가 가면 나타나는 블록", AreaFillKind.AppearDoor),
            ("신호가 가면 사라짐", AreaFillKind.DisappearDoor),
            ("신호가 가면 사라지는 블록", AreaFillKind.DisappearDoor),
            ("버튼문 테스트 열림", AreaFillKind.ButtonDoor),
            ("올라가면 보이는 영역", AreaFillKind.Blind)
        };

        // 영역 오브젝트 이름 "{이름}_Area_{N}"에서 이름만. 접미사가 없으면 그대로(어둠·탭 영역, 이름표 글자).
        public static string AreaNameOf(string objectName) {
            if (string.IsNullOrEmpty(objectName)) return "";
            var at = objectName.LastIndexOf(AreaSuffix, StringComparison.Ordinal);
            if (at <= 0) return objectName;
            var tail = objectName.Substring(at + AreaSuffix.Length);
            return tail.Length > 0 && tail.All(char.IsDigit) ? objectName.Substring(0, at) : objectName;
        }

        // 영역 오브젝트 이름이나 영역 이름(StageArea.Label) 어느 쪽이든 받는다.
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

        // 부모 하나(SignalGroup_{영역 오브젝트 이름}) 아래로 묶어 스위치·버튼 door에 연결하는 종류.
        // (예전에는 HES Receiver 목록에 넣었으나 버튼·스위치가 Receiver를 건드리지 않아 door 필드 방식으로 바꿈)
        public static bool UsesSignalGroup(AreaFillKind kind) =>
            kind == AreaFillKind.AppearDoor || kind == AreaFillKind.DisappearDoor || kind == AreaFillKind.ButtonDoor;

        // 묶은 부모의 처음 상태. 나타남만 꺼 두고, 사라짐·버튼 문은 켜 둔다(버튼·스위치가 끈다).
        public static bool StartsActive(AreaFillKind kind) => kind != AreaFillKind.AppearDoor;

        public static string GroupName(string markerName) => GroupPrefix + markerName;

        // 놓을 자리. 신호 블록은 칸마다 1x1(아래 행부터, 왼쪽부터), 버튼 문·Blind는 영역을 덮는 겹치지 않는 사각형마다 하나.
        // Blind를 경계 사각형 하나로 늘리면 L자 영역에서 영역 밖 칸까지 가리므로 쓰지 않는다.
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

        // 영역 오브젝트의 트리거 사각형들 → 칸(겹치는 칸은 한 번).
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

        // 자리마다 고정된 이름. 같은 자리면 다시 실행해도 같은 이름이라 중복을 알아본다.
        public static string PieceName(AreaFillKind kind, GridRect rect) =>
            $"{PiecePrefix}{kind}_{rect.X}_{rect.Y}_{rect.Width}x{rect.Height}";

        public static bool IsPieceName(string name) => name != null && name.StartsWith(PiecePrefix, StringComparison.Ordinal);

        // 이미 있는 자식 이름과 계획한 이름 → 새로 놓을 것 / 그대로 둘 것 / 지울 것(계획에 없는 옛 AreaFill_ 자식, 같은 이름 둘째부터).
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

        // 이름 목록 그대로(같은 이름이 둘이면 두 번째가 여기 들어간다).
        public IReadOnlyList<string> Remove { get; }
    }
}

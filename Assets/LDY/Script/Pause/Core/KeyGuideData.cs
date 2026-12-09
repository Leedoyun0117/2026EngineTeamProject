using System.Collections.Generic;

namespace LDY.Pause.Core {
    public enum KeyTab {
        General,
        Ability,
        Other
    }

    // Keys = 키보드 그림에서 켤 칸 id(KeyPicture.Cells), Mouse = 마우스 그림 켜기
    public sealed class KeyEntry {
        public KeyEntry(KeyTab tab, string label, string description, string source, bool mouse, params string[] keys)
            : this(tab, label, description, source, mouse, false, keys) {
        }

        private KeyEntry(KeyTab tab, string label, string description, string source, bool mouse, bool developer,
            string[] keys) {
            Developer = developer;
            Tab = tab;
            Label = label;
            Description = description;
            Source = source;
            Mouse = mouse;
            Keys = keys;
        }

        // 개발·디버그 키. 일반 키 가이드에선 숨김(KeyGuideFilter)
        public bool Developer { get; }

        public static KeyEntry ForDeveloper(KeyTab tab, string label, string description, string source,
            params string[] keys) => new KeyEntry(tab, label, description, source, false, true, keys);

        public KeyTab Tab { get; }
        public string Label { get; }
        public string Description { get; }
        public string Source { get; } // 확인한 코드 위치(보고용, 화면 비노출)
        public bool Mouse { get; }
        public IReadOnlyList<string> Keys { get; }
    }

    // 키 가이드 키는 이 표 한 곳에서만 관리. 새 키는 코드에서 읽는 곳 확인 후 추가
    // 읽는 곳 못 찾은 키(Y 조작 전환 등)는 일부러 제외
    public static class KeyGuideTable {
        public static readonly IReadOnlyList<KeyEntry> Entries = new[] {
            new KeyEntry(KeyTab.General, "A / D", "왼쪽 / 오른쪽으로 이동", "JJBInput Move(A,D), RopeInput", false, "A", "D"),
            new KeyEntry(KeyTab.General, "Space", "점프", "JJBInput Jump, RopeInput", false, "Space"),
            new KeyEntry(KeyTab.General, "F", "상호작용 (줄에서는 놓기, 복사 능력은 붙여넣기)", "JJBInput Interact, RopeInput Release, CopyPlayer_HTY fKey", false, "F"),
            new KeyEntry(KeyTab.General, "E", "흡수", "JJBInput Absorb", false, "E"),
            new KeyEntry(KeyTab.General, "Z", "이전 안전한 위치로 돌아가기", "UndoRunner zKey", false, "Z"),

            new KeyEntry(KeyTab.Ability, "C", "능력 사용", "HTY 스킬 Keyboard.current.cKey", false, "C"),
            new KeyEntry(KeyTab.Ability, "R", "대상 선택", "HTY 스킬 Keyboard.current.rKey", false, "R"),
            new KeyEntry(KeyTab.Ability, "Q", "능력 버리기", "SkillManager_HTY qKey", false, "Q"),
            new KeyEntry(KeyTab.Ability, "Tab", "복사/붙여넣기 전환, 순간이동", "CopyPlayer_HTY, TpPlayer_HTY tabKey", false, "Tab"),

            new KeyEntry(KeyTab.Other, "Alt", "누르는 동안 자유 포인터", "AltKeyInput <Keyboard>/alt", true, "Alt"),
            new KeyEntry(KeyTab.Other, "Esc", "일시정지 메뉴 / 뒤로", "PauseMenu", false, "Esc"),
            new KeyEntry(KeyTab.Other, "Backspace", "길게 누르면 현재 스테이지 다시 시작", "QuickRestart", false, "Backspace"),
            KeyEntry.ForDeveloper(KeyTab.Other, "F4", "화면 효과(CRT) 켜기/끄기", "CrtRuntime.ToggleKey", "F4")
        };

        // 개발 키(F4 등) 노출 여부. 기본 숨김(에디터·개발 빌드 포함)
        // 필요할 때만 Scripting Define Symbols에 LDY_SHOW_DEV_KEYS 추가
#if LDY_SHOW_DEV_KEYS
        public const bool ShowDeveloperKeys = true;
#else
        public const bool ShowDeveloperKeys = false;
#endif

        public static readonly IReadOnlyList<string> TabNames = new[] { "일반", "능력", "기타" };
    }

    // 단위: 1 = 키 한 칸. 코드로 그리는 사각형 임시 그림
    public sealed class KeyCell {
        public KeyCell(string id, string caption, float x, float y, float width, bool developer = false) {
            Developer = developer;
            Id = id;
            Caption = caption;
            X = x;
            Y = y;
            Width = width;
        }

        public bool Developer { get; }
        public string Id { get; }
        public string Caption { get; }
        public float X { get; }
        public float Y { get; }
        public float Width { get; }
    }

    public static class KeyPicture {
        public const float Columns = 8f;
        public const float Rows = 5f;

        public static readonly IReadOnlyList<KeyCell> Cells = new[] {
            new KeyCell("Esc", "Esc", 0f, 0f, 1.5f),
            new KeyCell("F4", "F4", 2f, 0f, 1f, true),
            new KeyCell("Backspace", "Bksp", 5.5f, 0f, 2f),
            new KeyCell("Tab", "Tab", 0f, 1f, 1.5f),
            new KeyCell("Q", "Q", 1.5f, 1f, 1f),
            new KeyCell("W", "W", 2.5f, 1f, 1f),
            new KeyCell("E", "E", 3.5f, 1f, 1f),
            new KeyCell("R", "R", 4.5f, 1f, 1f),
            new KeyCell("A", "A", 1.75f, 2f, 1f),
            new KeyCell("S", "S", 2.75f, 2f, 1f),
            new KeyCell("D", "D", 3.75f, 2f, 1f),
            new KeyCell("F", "F", 4.75f, 2f, 1f),
            new KeyCell("Z", "Z", 2.25f, 3f, 1f),
            new KeyCell("C", "C", 3.25f, 3f, 1f),
            new KeyCell("Alt", "Alt", 1.5f, 4f, 1.5f),
            new KeyCell("Space", "Space", 3f, 4f, 4f)
        };

        public static bool Has(string id) {
            foreach (var cell in Cells)
                if (cell.Id == id)
                    return true;
            return false;
        }
    }

    // 개발 키는 includeDeveloper일 때만 남김
    public static class KeyGuideFilter {
        public static IReadOnlyList<KeyEntry> Visible(IReadOnlyList<KeyEntry> table, bool includeDeveloper) {
            var result = new List<KeyEntry>(table.Count);
            foreach (var entry in table)
                if (includeDeveloper || !entry.Developer)
                    result.Add(entry);
            return result;
        }

        public static IReadOnlyList<KeyCell> VisibleCells(IReadOnlyList<KeyCell> cells, bool includeDeveloper) {
            var result = new List<KeyCell>(cells.Count);
            foreach (var cell in cells)
                if (includeDeveloper || !cell.Developer)
                    result.Add(cell);
            return result;
        }
    }

    // 탭(좌우), 줄(위아래), 맨 아래 "뒤로 가기" 상태. 엔진 의존 없음
    public sealed class KeyGuideModel {
        private readonly IReadOnlyList<KeyEntry> _table;
        private readonly WrapCursor _tab = new WrapCursor(KeyGuideTable.TabNames.Count);
        private readonly WrapCursor _focus = new WrapCursor(1);
        private readonly List<KeyEntry> _rows = new List<KeyEntry>();

        public KeyGuideModel(IReadOnlyList<KeyEntry> table) {
            _table = table;
            Rebuild();
        }

        public KeyTab Tab => (KeyTab)_tab.Index;
        public IReadOnlyList<KeyEntry> Rows => _rows;

        // 0..Rows.Count-1은 줄, Rows.Count는 "뒤로 가기"
        public int Focus => _focus.Index;
        public bool BackFocused => _focus.Index == _rows.Count;
        public KeyEntry SelectedEntry => BackFocused ? null : _rows[_focus.Index];

        public void Reset() {
            _tab.Set(0);
            Rebuild();
        }

        public bool MoveTab(int direction) {
            if (!_tab.Move(direction)) return false;
            Rebuild();
            return true;
        }

        public void SetTab(KeyTab tab) {
            _tab.Set((int)tab);
            Rebuild();
        }

        public void MoveFocus(int direction) => _focus.Move(direction);

        public void SetFocus(int index) => _focus.Set(index);

        // 탭 강조용
        public ISet<string> TabKeys() {
            var set = new HashSet<string>();
            foreach (var row in _rows)
                foreach (var key in row.Keys)
                    set.Add(key);
            return set;
        }

        // 선택 줄 키는 더 진하게
        public bool IsSelectedKey(string id) {
            var entry = SelectedEntry;
            if (entry == null) return false;
            foreach (var key in entry.Keys)
                if (key == id)
                    return true;
            return false;
        }

        public bool MouseLit => SelectedEntry != null && SelectedEntry.Mouse;
        public bool TabUsesMouse() {
            foreach (var row in _rows)
                if (row.Mouse)
                    return true;
            return false;
        }

        private void Rebuild() {
            _rows.Clear();
            foreach (var entry in _table)
                if (entry.Tab == Tab)
                    _rows.Add(entry);
            _focus.Resize(_rows.Count + 1);
            _focus.Set(0);
        }
    }
}

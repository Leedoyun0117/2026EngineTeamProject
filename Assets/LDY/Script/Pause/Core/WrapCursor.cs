using System;

namespace LDY.Pause.Core {
    // 0..Count-1을 도는 선택 위치. 메뉴 항목, 탭, 목록 줄이 모두 같은 규칙을 쓴다.
    public sealed class WrapCursor {
        public WrapCursor(int count) {
            Count = Math.Max(0, count);
        }

        public int Count { get; private set; }
        public int Index { get; private set; }

        // 위/왼쪽(-1), 아래/오른쪽(+1). 끝에서는 반대쪽으로 돈다. 바뀌었으면 true
        public bool Move(int direction) {
            if (Count == 0 || direction == 0) return false;
            var next = (Index + Math.Sign(direction)) % Count;
            next = next < 0 ? next + Count : next;
            if (next == Index) return false;
            Index = next;
            return true;
        }

        public void Set(int index) => Index = Count == 0 ? 0 : Math.Min(Count - 1, Math.Max(0, index));

        public void Resize(int count) {
            Count = Math.Max(0, count);
            Set(Index);
        }
    }
}

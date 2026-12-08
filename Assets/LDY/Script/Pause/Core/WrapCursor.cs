using System;

namespace LDY.Pause.Core {
    // 메뉴 항목·탭·목록 줄 공용 순환 커서
    public sealed class WrapCursor {
        public WrapCursor(int count) {
            Count = Math.Max(0, count);
        }

        public int Count { get; private set; }
        public int Index { get; private set; }

        // 끝에서 반대쪽으로 순환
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

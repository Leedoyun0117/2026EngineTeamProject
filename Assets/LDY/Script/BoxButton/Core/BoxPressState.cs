using System.Collections.Generic;

namespace LDY.BoxButton.Core {
    // 올라온 상자를 id로 카운트 - 둘이 겹쳐도 마지막 하나가 내려갈 때 풀림
    // latch=true(기본)면 한 번 눌린 뒤엔 상자가 내려가도 유지
    public sealed class BoxPressState {
        private readonly HashSet<int> _on = new HashSet<int>();

        public BoxPressState(bool latch = true) {
            Latch = latch;
        }

        public bool Latch { get; }
        public bool IsPressed { get; private set; }
        public int BoxCount => _on.Count;

        // 새로 눌렸을 때만 true
        public bool Enter(int boxId) {
            _on.Add(boxId);
            return Refresh();
        }

        // 풀렸을 때 true(래치면 안 풀림)
        public bool Exit(int boxId) {
            _on.Remove(boxId);
            return Refresh();
        }

        // 상자가 사라진 경우 등 목록만 초기화
        public bool Clear() {
            _on.Clear();
            return Refresh();
        }

        private bool Refresh() {
            var next = _on.Count > 0 || (Latch && IsPressed);
            if (next == IsPressed) return false;
            IsPressed = next;
            return true;
        }
    }
}

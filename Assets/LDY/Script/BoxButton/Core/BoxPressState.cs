using System.Collections.Generic;

namespace LDY.BoxButton.Core {
    // 상자 전용 버튼의 눌림 상태. 올라와 있는 상자를 id로 센다(둘이 겹쳐도 마지막 하나가 내려갈 때 풀린다).
    // latch=true(기본)면 한 번 눌린 뒤 상자가 내려가도 눌린 채로 둔다.
    public sealed class BoxPressState {
        private readonly HashSet<int> _on = new HashSet<int>();

        public BoxPressState(bool latch = true) {
            Latch = latch;
        }

        public bool Latch { get; }
        public bool IsPressed { get; private set; }
        public int BoxCount => _on.Count;

        // 눌림이 새로 바뀌면 true.
        public bool Enter(int boxId) {
            _on.Add(boxId);
            return Refresh();
        }

        // 눌림이 풀리면 true(래치면 풀리지 않는다).
        public bool Exit(int boxId) {
            _on.Remove(boxId);
            return Refresh();
        }

        // 상자가 사라진 경우 등 목록만 비운다.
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

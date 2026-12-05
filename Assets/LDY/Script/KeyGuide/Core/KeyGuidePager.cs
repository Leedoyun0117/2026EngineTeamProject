namespace LDY.KeyGuide.Core {
    // 처음 실행 때 자동으로 연 것인지, 설정 창에서 다시 연 것인지.
    public enum KeyGuideOpenMode {
        FirstRun,
        Review
    }

    // 키 가이드 슬라이드의 상태: 현재 장, 마지막 장을 한 번이라도 봤는지. 엔진을 모른다.
    // 양 끝에서 더 가려는 이동은 무시한다(되돌아 감기 없음).
    public sealed class KeyGuidePager {
        public KeyGuidePager(int count) {
            Count = count < 0 ? 0 : count;
            Reset(KeyGuideOpenMode.FirstRun);
        }

        public int Count { get; }
        public int Index { get; private set; }
        public KeyGuideOpenMode Mode { get; private set; }

        // 마지막 장에 한 번이라도 닿았는지. 닿은 뒤에는 앞 장으로 돌아가도 유지된다.
        public bool ReachedEnd { get; private set; }

        public bool IsFirst => Index <= 0;
        public bool IsLast => Count == 0 || Index >= Count - 1;
        public bool CanGoPrevious => !IsFirst;
        public bool CanGoNext => !IsLast;

        // Enter/Space/닫기 버튼으로 닫을 수 있는지: 끝까지 본 뒤에만.
        public bool CanClose => ReachedEnd;

        // ESC로 닫을 수 있는지: 다시 보기일 때만 아무 장에서나.
        public bool CanCancel => Mode == KeyGuideOpenMode.Review;

        public void Reset(KeyGuideOpenMode mode) {
            Mode = mode;
            Index = 0;
            ReachedEnd = IsLast; // 한 장(또는 빈) 가이드는 처음부터 끝이다
        }

        // direction: -1 이전, +1 다음. 실제로 장이 바뀌었으면 true. 끝에서는 아무것도 안 하고 false.
        public bool Move(int direction) {
            if (direction < 0 && !CanGoPrevious) return false;
            if (direction > 0 && !CanGoNext) return false;
            if (direction == 0) return false;
            Index += direction < 0 ? -1 : 1;
            if (IsLast) ReachedEnd = true;
            return true;
        }
    }
}

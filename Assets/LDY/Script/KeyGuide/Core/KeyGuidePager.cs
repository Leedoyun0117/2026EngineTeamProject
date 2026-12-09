namespace LDY.KeyGuide.Core {
    // 첫 실행 자동 열기 vs 설정 창에서 다시 열기
    public enum KeyGuideOpenMode {
        FirstRun,
        Review
    }

    // 현재 장 + 마지막 장 도달 여부. 엔진 의존 없음
    // 양 끝에서 더 가려는 이동은 무시(순환 없음)
    public sealed class KeyGuidePager {
        public KeyGuidePager(int count) {
            Count = count < 0 ? 0 : count;
            Reset(KeyGuideOpenMode.FirstRun);
        }

        public int Count { get; }
        public int Index { get; private set; }
        public KeyGuideOpenMode Mode { get; private set; }

        // 한 번 닿으면 앞 장으로 돌아가도 유지
        public bool ReachedEnd { get; private set; }

        public bool IsFirst => Index <= 0;
        public bool IsLast => Count == 0 || Index >= Count - 1;
        public bool CanGoPrevious => !IsFirst;
        public bool CanGoNext => !IsLast;

        // Enter/Space/닫기는 끝까지 본 뒤에만
        public bool CanClose => ReachedEnd;

        // ESC는 다시 보기 모드에서만, 아무 장에서나
        public bool CanCancel => Mode == KeyGuideOpenMode.Review;

        public void Reset(KeyGuideOpenMode mode) {
            Mode = mode;
            Index = 0;
            ReachedEnd = IsLast; // 한 장(또는 빈) 가이드는 처음부터 끝
        }

        // -1 이전, +1 다음. 장이 바뀌면 true, 끝에선 false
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

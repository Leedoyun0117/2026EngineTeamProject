namespace LDY.Pause.Core {
    public enum HoldWindowAction {
        None,
        Open,
        Update, // 이미 떠 있음. 막대만 갱신
        Close // 취소로 닫음
    }

    // 길게 누르는 동안 로딩 창 열기/닫기 시점 결정. 엔진 의존 없음
    // held는 누른 순간부터 세서 delay 중에도 흐름 → 창이 뜰 때 막대가 이미 그만큼 차 있음
    public sealed class HoldWindowPlan {
        public bool IsOpen { get; private set; }

        public HoldWindowAction Next(bool holding, float heldSeconds, float delaySeconds) {
            var want = holding && heldSeconds > 0f && heldSeconds >= delaySeconds;
            if (want) {
                if (IsOpen) return HoldWindowAction.Update;
                IsOpen = true;
                return HoldWindowAction.Open;
            }

            if (!IsOpen) return HoldWindowAction.None;
            IsOpen = false;
            return HoldWindowAction.Close;
        }

        // 창을 로더에 넘긴 뒤로는 여기서 안 닫음
        public void Release() => IsOpen = false;
    }
}

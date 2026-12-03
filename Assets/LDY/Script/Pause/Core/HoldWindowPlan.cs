namespace LDY.Pause.Core {
    public enum HoldWindowAction {
        None,
        Open, // 창을 띄운다
        Update, // 이미 떠 있다. 막대만 갱신
        Close // 취소로 닫는다
    }

    // 길게 누르는 동안 로딩 창을 언제 띄우고 닫을지. 엔진을 모른다.
    // 누른 시간(held)은 눌렀을 때부터 세므로, 지연(delay) 동안에도 시간은 흐르고 창이 뜨는 순간 막대는 그 시간에 맞는다.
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

        // 창을 로더에 넘겼다. 이후 이쪽에서는 닫지 않는다.
        public void Release() => IsOpen = false;
    }
}

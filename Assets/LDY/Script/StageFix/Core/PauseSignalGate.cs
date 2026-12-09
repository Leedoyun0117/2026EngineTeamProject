namespace LDY.StageFix.Core {
    // 신호로 사라지는 문(벽) vs 일시정지 우선순위
    // 평소 켜짐(막음), 신호 오면 꺼짐. 일시정지 고정 중엔 신호가 와도 고정 순간 상태 유지
    // 고정 풀리면 그때 신호 상태를 따름(버튼이 이미 눌렸으면 그 순간 사라짐)
    public sealed class PauseSignalGate {
        private bool _held;
        private bool _heldVisible;
        private bool _signalOn;

        public bool Held => _held;
        public bool SignalOn => _signalOn;

        public bool Visible => _held ? _heldVisible : !_signalOn;

        // 릴리즈 직후 확인용
        public bool PendingClose => _held && _signalOn && _heldVisible;

        public void SetSignal(bool on) => _signalOn = on;

        public void Hold() {
            if (_held)
                return;
            _heldVisible = !_signalOn;
            _held = true;
        }

        // 지금 꺼져야 하면 true
        public bool Release() {
            if (!_held)
                return false;
            var hideNow = _heldVisible && _signalOn;
            _held = false;
            return hideNow;
        }

        public static bool Resolve(bool signalOn, bool held, bool visibleWhenHeld) => held ? visibleWhenHeld : !signalOn;
    }
}

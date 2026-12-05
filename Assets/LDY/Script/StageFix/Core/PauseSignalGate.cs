namespace LDY.StageFix.Core {
    // 신호로 사라지는 문(벽)과 일시정지의 우선순위.
    // 문은 평소 켜져(막고) 있고, 신호가 오면 꺼진다. 일시정지로 고정된 동안은 신호가 와도 고정 순간의 상태를 지킨다.
    // 고정이 풀리면 그때의 신호 상태를 따른다(버튼이 이미 눌렸다면 그 순간 사라진다).
    public sealed class PauseSignalGate {
        private bool _held;
        private bool _heldVisible;
        private bool _signalOn;

        public bool Held => _held;
        public bool SignalOn => _signalOn;

        // 문이 지금 켜져(보이고 막고) 있어야 하는가.
        public bool Visible => _held ? _heldVisible : !_signalOn;

        // 고정이 풀리고 신호 때문에 지금 꺼져야 하는데 아직 켜져 있던 문인가(릴리즈 직후 확인용).
        public bool PendingClose => _held && _signalOn && _heldVisible;

        public void SetSignal(bool on) => _signalOn = on;

        public void Hold() {
            if (_held)
                return;
            _heldVisible = !_signalOn;
            _held = true;
        }

        // 고정을 푼다. 푼 뒤 Visible이 신호 상태를 따른다. 지금 꺼져야 하면 true.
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

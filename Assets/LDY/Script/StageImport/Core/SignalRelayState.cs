namespace LDY.StageImport.Core {
    // 신호 중계(SignalRelay)의 상태 기계(엔진 없이). 버튼·레버가 중계 오브젝트(door)를 끄면 "눌림", 다시 켜면 "풀림".
    // 눌림: 끄면 꺼질 묶음은 꺼지고 켜질 묶음은 켜진다. 풀림은 반대.
    // 씬 시작 때의 첫 OnEnable은 무시한다(처음 상태는 씬에 저장된 그대로). 같은 상태를 다시 넣으면 바뀌지 않는다(Switch가 매 프레임 SetActive).
    public sealed class SignalRelayState {
        private bool _started;

        public bool Pressed { get; private set; }

        // 끄면 꺼질 묶음이 지금 켜져 있어야 하는가.
        public bool HideGroupsActive => !Pressed;

        // 켜질 묶음이 지금 켜져 있어야 하는가.
        public bool ShowGroupsActive => Pressed;

        // 묶음 상태를 다시 맞춰야 하면 true.
        public bool OnEnabled() {
            if (!_started) {
                _started = true;
                return false;
            }

            return Set(false);
        }

        public bool OnDisabled() {
            _started = true;
            return Set(true);
        }

        private bool Set(bool pressed) {
            if (Pressed == pressed) return false;
            Pressed = pressed;
            return true;
        }
    }
}

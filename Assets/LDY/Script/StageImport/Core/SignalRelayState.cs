namespace LDY.StageImport.Core {
    // 엔진 없음. 버튼·레버가 중계 오브젝트(door)를 끄면 "눌림", 다시 켜면 "풀림"
    // 눌림: 끌 묶음 꺼짐 + 켤 묶음 켜짐. 풀림은 반대
    // 씬 시작 첫 OnEnable은 무시(초기 상태는 씬 저장값). 같은 상태 재입력은 무시(Switch가 매 프레임 SetActive)
    public sealed class SignalRelayState {
        private bool _started;

        public bool Pressed { get; private set; }

        public bool HideGroupsActive => !Pressed;

        public bool ShowGroupsActive => Pressed;

        // 묶음 상태 재동기화 필요하면 true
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

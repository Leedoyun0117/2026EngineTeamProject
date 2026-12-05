namespace LDY.ObjectAnim {
    public enum PulseChange { None, TurnedOn, TurnedOff }

    // 상태가 없는 이벤트형 레버(HES For2_2.Switch, For2_1.Switch: 플레이어가 닿을 때마다 한 번 동작)의 그림 타이머.
    // 닿으면 켜지고(on 그림) duration초 뒤에 꺼진다(off 그림). 켜져 있는 동안 또 닿으면 시간을 다시 채운다.
    public sealed class PulseTimer {
        private float _remaining;

        public PulseTimer(float duration) {
            Duration = duration > 0f ? duration : 0.3f;
        }

        public float Duration { get; }
        public bool IsOn { get; private set; }

        public PulseChange Trigger() {
            _remaining = Duration;
            if (IsOn) return PulseChange.None;
            IsOn = true;
            return PulseChange.TurnedOn;
        }

        public PulseChange Tick(float deltaTime) {
            if (!IsOn) return PulseChange.None;
            _remaining -= deltaTime > 0f ? deltaTime : 0f;
            if (_remaining > 0f) return PulseChange.None;
            IsOn = false;
            return PulseChange.TurnedOff;
        }
    }
}

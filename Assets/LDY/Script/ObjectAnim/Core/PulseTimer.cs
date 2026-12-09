namespace LDY.ObjectAnim {
    public enum PulseChange { None, TurnedOn, TurnedOff }

    // 상태 없는 이벤트형 레버(HES For2_2.Switch, For2_1.Switch)용 그림 타이머
    // 닿으면 on, duration초 후 off. on 중에 또 닿으면 시간 재충전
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

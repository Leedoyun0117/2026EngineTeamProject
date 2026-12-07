namespace LDY.ObjectAnim {
    public enum LeverSource { Reflection, Mirror }

    public enum LeverChange { None, TurnedOn, TurnedOff }

    // 기본은 HES Switch의 private bool을 리플렉션으로 읽음,
    // 필드를 못 찾거나 읽기 실패 시 트리거 진입마다 토글하는 Mirror로 전환(HES도 진입마다 토글)
    public sealed class LeverTracker {
        public LeverTracker(bool reflectionAvailable, bool initialOn = false) {
            Source = reflectionAvailable ? LeverSource.Reflection : LeverSource.Mirror;
            IsOn = initialOn;
        }

        public LeverSource Source { get; private set; }
        public bool IsOn { get; private set; }

        // Reflection 모드: 값 변화 감지. Mirror에선 무시
        public LeverChange Observe(bool reflectedOn) {
            if (Source != LeverSource.Reflection || reflectedOn == IsOn) return LeverChange.None;
            return Set(reflectedOn);
        }

        // Mirror 모드: Player 태그 진입마다 토글. Reflection에선 무시
        public LeverChange Entered() {
            return Source == LeverSource.Mirror ? Set(!IsOn) : LeverChange.None;
        }

        // 읽기 실패 시 현재 상태를 이어받아 Mirror로 전환
        public void FallBackToMirror() {
            Source = LeverSource.Mirror;
        }

        private LeverChange Set(bool on) {
            IsOn = on;
            return on ? LeverChange.TurnedOn : LeverChange.TurnedOff;
        }
    }
}

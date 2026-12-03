namespace LDY.ObjectAnim {
    public enum LeverSource { Reflection, Mirror }

    public enum LeverChange { None, TurnedOn, TurnedOff }

    // 레버의 켜짐 상태를 두 방법으로 따라간다. 기본은 HES Switch의 private bool을 읽는 것(Reflection)이고,
    // 필드를 못 찾거나 읽다 실패하면 트리거 진입마다 토글하는 Mirror로 바뀐다(HES도 진입마다 토글한다).
    public sealed class LeverTracker {
        public LeverTracker(bool reflectionAvailable, bool initialOn = false) {
            Source = reflectionAvailable ? LeverSource.Reflection : LeverSource.Mirror;
            IsOn = initialOn;
        }

        public LeverSource Source { get; private set; }
        public bool IsOn { get; private set; }

        // Reflection: 읽은 값이 바뀌었는지. Mirror에서는 읽은 값을 쓰지 않는다.
        public LeverChange Observe(bool reflectedOn) {
            if (Source != LeverSource.Reflection || reflectedOn == IsOn) return LeverChange.None;
            return Set(reflectedOn);
        }

        // Mirror: Player 태그가 트리거에 들어올 때마다 토글. Reflection에서는 값을 읽으므로 무시한다.
        public LeverChange Entered() {
            return Source == LeverSource.Mirror ? Set(!IsOn) : LeverChange.None;
        }

        // 읽기 실패 시 지금 상태를 이어받아 Mirror로 바꾼다.
        public void FallBackToMirror() {
            Source = LeverSource.Mirror;
        }

        private LeverChange Set(bool on) {
            IsOn = on;
            return on ? LeverChange.TurnedOn : LeverChange.TurnedOff;
        }
    }
}

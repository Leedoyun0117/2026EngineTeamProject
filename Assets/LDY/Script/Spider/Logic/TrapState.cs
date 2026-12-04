namespace LDY.Spider {
    public enum TrapPhase {
        Armed,
        Snapped
    }

    public enum TrapOutcome {
        None,
        KillPlayer,
        SeverLeg,
        KillSpider
    }

    public sealed class TrapState {
        public TrapPhase Phase { get; private set; } = TrapPhase.Armed;

        public TrapOutcome PlayerTouched() => Trigger(TrapOutcome.KillPlayer);

        public TrapOutcome NeedleTouched() => Trigger(TrapOutcome.SeverLeg);

        public TrapOutcome BodyTouched() => Trigger(TrapOutcome.KillSpider);

        private TrapOutcome Trigger(TrapOutcome outcome) {
            if (Phase == TrapPhase.Snapped)
                return TrapOutcome.None;

            Phase = TrapPhase.Snapped;
            return outcome;
        }
    }
}

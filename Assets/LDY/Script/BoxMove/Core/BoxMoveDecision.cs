namespace LDY.BoxMove.Core {
    public enum BoxMoveKind {
        None,
        Push,
        Pull,

        // 잡고 정지: 마지막 push/pull 첫 프레임에서 멈춘다.
        Hold
    }

    public enum BoxMoveReason {
        NoBox,
        Rope,
        Airborne,
        NoInput,
        AwayFromTouch,
        TouchToward,
        DragToward,
        DragAway,
        DragIdle
    }

    public readonly struct BoxMoveDecision {
        public readonly BoxMoveKind Kind;
        public readonly BoxMoveReason Reason;

        // 상자가 있는 쪽(-1, 0, 1). 그림이 이쪽을 본다.
        public readonly int Side;

        // Hold일 때 멈출 클립이 pull인지(아니면 push).
        public readonly bool HoldPull;

        public BoxMoveDecision(BoxMoveKind kind, BoxMoveReason reason, int side, bool holdPull) {
            Kind = kind;
            Reason = reason;
            Side = side;
            HoldPull = holdPull;
        }

        public bool Active => Kind != BoxMoveKind.None;

        public bool SameAs(in BoxMoveDecision other) =>
            Kind == other.Kind && Reason == other.Reason && Side == other.Side && HoldPull == other.HoldPull;

        public override string ToString() =>
            Kind == BoxMoveKind.Hold ? $"Hold({(HoldPull ? "pull" : "push")}) {Reason} side {Side}" : $"{Kind} {Reason} side {Side}";
    }
}

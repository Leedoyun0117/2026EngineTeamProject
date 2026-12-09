namespace LDY.BoxMove.Core {
    // 판정은 BoxMoveTracker 담당
    public readonly struct BoxMoveFacts {
        // DragSkill_HTY가 잡은 상태
        public readonly bool Dragging;

        // Dragging일 때만 유효
        public readonly float DragOffsetX;

        // 안 잡은 상태에서 옆면에 닿은 상자 쪽(-1 왼쪽, 0 없음, 1 오른쪽)
        public readonly int TouchSide;

        public readonly float InputX;
        public readonly bool Grounded;
        public readonly bool OnRope;

        public BoxMoveFacts(bool dragging, float dragOffsetX, int touchSide, float inputX, bool grounded = true,
            bool onRope = false) {
            Dragging = dragging;
            DragOffsetX = dragOffsetX;
            TouchSide = touchSide < 0 ? -1 : touchSide > 0 ? 1 : 0;
            InputX = inputX;
            Grounded = grounded;
            OnRope = onRope;
        }

        public BoxMoveFacts WithBody(bool grounded, bool onRope) =>
            new BoxMoveFacts(Dragging, DragOffsetX, TouchSide, InputX, grounded, onRope);
    }
}

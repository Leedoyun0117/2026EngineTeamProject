namespace LDY.BoxMove.Core {
    // 한 프레임에 센서가 읽은 사실. 판정은 BoxMoveTracker가 한다.
    public readonly struct BoxMoveFacts {
        // 드래그 관절이 켜져 있고 상자가 연결돼 있음(DragSkill_HTY가 잡은 상태).
        public readonly bool Dragging;

        // 잡은 상자 x - 플레이어 x. Dragging일 때만 의미가 있다.
        public readonly float DragOffsetX;

        // 잡지 않은 상태에서 옆면에 닿은 상자 쪽(-1 왼쪽, 0 없음, 1 오른쪽).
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

        // 센서 값에 몸 상태(땅, 로프)를 더한 복사본.
        public BoxMoveFacts WithBody(bool grounded, bool onRope) =>
            new BoxMoveFacts(Dragging, DragOffsetX, TouchSide, InputX, grounded, onRope);
    }
}

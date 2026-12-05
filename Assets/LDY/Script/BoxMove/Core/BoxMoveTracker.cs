namespace LDY.BoxMove.Core {
    // 매 프레임 센서 사실을 받아 push/pull/hold/none을 정한다.
    // - 로프 중, 또는 땅에서 groundGrace 넘게 떨어져 있으면 none(점프·낙하·로프 그림으로 넘김).
    // - 잡음: 상자 쪽 입력 = push, 반대 입력 = pull(뒷걸음), 입력 없음 = 마지막 push/pull 첫 프레임에서 정지.
    // - 안 잡음: 옆면에 닿은 상자 쪽으로 입력할 때만 push.
    public sealed class BoxMoveTracker {
        private readonly BoxMoveSettings _settings;
        private float _airTime = float.PositiveInfinity;
        private int _dragSide;
        private bool _lastPull;
        private bool _wasDragging;

        public BoxMoveTracker(BoxMoveSettings settings) {
            _settings = settings ?? new BoxMoveSettings();
        }

        public BoxMoveDecision Last { get; private set; }

        public BoxMoveDecision Step(in BoxMoveFacts facts, float deltaTime) {
            _airTime = facts.Grounded ? 0f : _airTime + (deltaTime > 0f ? deltaTime : 0f);
            var airborne = !facts.Grounded && _airTime > _settings.GroundGrace;
            var input = BoxMoveRules.InputSign(facts.InputX, _settings.InputDeadZone);

            if (!facts.Dragging) {
                _wasDragging = false;
                _dragSide = 0;
            }
            else {
                // 새로 잡으면 방향과 정지 클립(push)을 새로 시작한다.
                if (!_wasDragging) {
                    _dragSide = 0;
                    _lastPull = false;
                }

                _wasDragging = true;
                _dragSide = BoxMoveRules.SideFromOffset(facts.DragOffsetX, _settings.SideDeadZone, _dragSide);
            }

            if (facts.OnRope)
                return Set(BoxMoveKind.None, BoxMoveReason.Rope, 0);

            if (facts.Dragging)
                return Drag(input, airborne);

            if (facts.TouchSide == 0)
                return Set(BoxMoveKind.None, BoxMoveReason.NoBox, 0);
            if (airborne)
                return Set(BoxMoveKind.None, BoxMoveReason.Airborne, facts.TouchSide);
            if (input == 0)
                return Set(BoxMoveKind.None, BoxMoveReason.NoInput, facts.TouchSide);
            if (input != facts.TouchSide)
                return Set(BoxMoveKind.None, BoxMoveReason.AwayFromTouch, facts.TouchSide);

            _lastPull = false;
            return Set(BoxMoveKind.Push, BoxMoveReason.TouchToward, facts.TouchSide);
        }

        private BoxMoveDecision Drag(int input, bool airborne) {
            if (airborne)
                return Set(BoxMoveKind.None, BoxMoveReason.Airborne, _dragSide);

            var kind = BoxMoveRules.DragKind(input, _dragSide);
            switch (kind) {
                case BoxMoveKind.Push:
                    _lastPull = false;
                    return Set(kind, BoxMoveReason.DragToward, _dragSide);
                case BoxMoveKind.Pull:
                    _lastPull = true;
                    return Set(kind, BoxMoveReason.DragAway, _dragSide);
                default:
                    return Set(BoxMoveKind.Hold, BoxMoveReason.DragIdle, _dragSide);
            }
        }

        private BoxMoveDecision Set(BoxMoveKind kind, BoxMoveReason reason, int side) {
            Last = new BoxMoveDecision(kind, reason, side, kind == BoxMoveKind.Hold && _lastPull);
            return Last;
        }
    }
}

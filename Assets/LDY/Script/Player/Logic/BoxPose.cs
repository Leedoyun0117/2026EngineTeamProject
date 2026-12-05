using LDY.BoxMove.Core;

namespace LDY.Script {
    public enum BoxPose {
        None,
        Push,
        Pull,

        // 잡고 정지. 상태기계가 마지막 push/pull 첫 프레임에서 멈춘다.
        Grip
    }

    // 상자 센서. 판정은 하지 않고 사실(잡았는지, 잡은 상자 위치, 닿은 옆면, 입력)만 준다.
    // 판정은 LDY.BoxMove.Core.BoxMoveTracker가 한다.
    public interface IBoxPoseSource {
        BoxMoveFacts BoxFacts { get; }

        // [AnimDbg] 로그용 상자 이름(없으면 빈 문자열).
        string BoxLabel { get; }
    }

    public static class BoxPoseRules {
        public static BoxPose PoseFor(BoxMoveKind kind) {
            switch (kind) {
                case BoxMoveKind.Push:
                    return BoxPose.Push;
                case BoxMoveKind.Pull:
                    return BoxPose.Pull;
                case BoxMoveKind.Hold:
                    return BoxPose.Grip;
                default:
                    return BoxPose.None;
            }
        }

        public static PlayerAnimId AnimFor(BoxPose pose) {
            switch (pose) {
                case BoxPose.Push:
                    return PlayerAnimId.Push;
                case BoxPose.Pull:
                    return PlayerAnimId.Pull;
                default:
                    return PlayerAnimId.Grip;
            }
        }

        public static bool IsBoxAnim(PlayerAnimId id) =>
            id == PlayerAnimId.Push || id == PlayerAnimId.Pull || id == PlayerAnimId.Grip || id == PlayerAnimId.Drag;

        // 상자 애니 중에는 상자 쪽을 본다(당길 때도 상자를 보고 뒷걸음). 상자 쪽을 모르면 평소 방향.
        public static int Facing(PlayerAnimId id, int boxSide, int moveFacing) =>
            IsBoxAnim(id) && boxSide != 0 ? boxSide : moveFacing;
    }
}

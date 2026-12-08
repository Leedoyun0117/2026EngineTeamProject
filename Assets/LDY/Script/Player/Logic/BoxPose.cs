using LDY.BoxMove.Core;

namespace LDY.Script {
    public enum BoxPose {
        None,
        Push,
        Pull,

        // 잡고 정지. 마지막 push/pull 첫 프레임에서 멈춤
        Grip
    }

    // 상자 센서. 판정 없이 사실(잡았는지, 상자 위치, 닿은 옆면, 입력)만 제공
    // 판정은 LDY.BoxMove.Core.BoxMoveTracker
    public interface IBoxPoseSource {
        BoxMoveFacts BoxFacts { get; }

        // 없으면 빈 문자열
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

        // 상자 애니 중엔 상자 쪽을 봄(당길 때도 뒷걸음). 상자 쪽 모르면 평소 방향
        public static int Facing(PlayerAnimId id, int boxSide, int moveFacing) =>
            IsBoxAnim(id) && boxSide != 0 ? boxSide : moveFacing;
    }
}

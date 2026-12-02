using System;

namespace LDY.Script {
    public enum BoxPose {
        None,
        Push,
        Pull,
        Grip
    }

    public interface IBoxPoseSource {
        BoxPose BoxPose { get; }

        // 상자가 있는 쪽(-1 왼쪽, 1 오른쪽, 0 모름). 밀기·당기기·잡고 서기 중 그림이 상자를 보게 한다.
        int BoxSide { get; }
    }

    // 드래그 관절이 켜져 있으면 입력 방향으로 밀기/당기기/잡고 서기를 나눈다(공중이어도 그대로).
    // 잡지 않았으면 땅 위에서 상자 옆면에 닿은 채 그쪽으로 입력할 때만 밀기(몸으로 밀기).
    public static class BoxPoseRules {
        public const float InputDeadZone = 0.1f;

        // boxSide: 드래그 중이면 잡은 상자 쪽, 아니면 접촉한 옆면 쪽(-1, 0, 1).
        public static BoxPose Resolve(bool dragJointActive, bool grounded, int boxSide, float inputX) {
            var hasInput = Math.Abs(inputX) >= InputDeadZone;
            if (dragJointActive) {
                if (!hasInput || boxSide == 0)
                    return BoxPose.Grip;

                return Math.Sign(inputX) == boxSide ? BoxPose.Push : BoxPose.Pull;
            }

            if (!grounded || boxSide == 0 || !hasInput)
                return BoxPose.None;

            return Math.Sign(inputX) == boxSide ? BoxPose.Push : BoxPose.None;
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

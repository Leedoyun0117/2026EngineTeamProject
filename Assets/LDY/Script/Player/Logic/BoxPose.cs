using System;

namespace LDY.Script {
    public enum BoxPose {
        None,
        Push,
        Drag
    }

    public interface IBoxPoseSource {
        BoxPose BoxPose { get; }

        // 상자가 있는 쪽(-1 왼쪽, 1 오른쪽, 0 모름). 밀기·드래그 중 그림이 상자를 보게 한다.
        int BoxSide { get; }
    }

    // 드래그 관절이 켜져 있으면 드래그. 아니면 땅 위에서 상자 옆면에 닿은 채 그쪽으로 입력할 때만 밀기.
    public static class BoxPoseRules {
        public const float InputDeadZone = 0.1f;

        public static BoxPose Resolve(bool dragJointActive, bool grounded, int contactSide, float inputX) {
            if (dragJointActive)
                return BoxPose.Drag;
            if (!grounded || contactSide == 0 || Math.Abs(inputX) < InputDeadZone)
                return BoxPose.None;

            return Math.Sign(inputX) == contactSide ? BoxPose.Push : BoxPose.None;
        }
    }
}

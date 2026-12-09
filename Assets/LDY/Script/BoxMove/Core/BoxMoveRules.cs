using System;

namespace LDY.BoxMove.Core {
    public static class BoxMoveRules {
        // |x| < deadZone 이면 0
        public static int InputSign(float inputX, float deadZone) =>
            Math.Abs(inputX) < Math.Max(0f, deadZone) ? 0 : Math.Sign(inputX);

        // 데드존 안이면 이전 방향 유지
        public static int SideFromOffset(float offsetX, float deadZone, int previousSide) {
            if (Math.Abs(offsetX) < Math.Max(0f, deadZone))
                return previousSide < 0 ? -1 : previousSide > 0 ? 1 : 0;

            return Math.Sign(offsetX);
        }

        public static BoxMoveKind DragKind(int inputSign, int side) {
            if (inputSign == 0 || side == 0)
                return BoxMoveKind.Hold;

            return inputSign == side ? BoxMoveKind.Push : BoxMoveKind.Pull;
        }

        // 부모 회전(Y 180)·음수 스케일 중 하나만 있으면 이미 좌우 반전된 상태
        public static bool IsMirrored(bool rightPointsLeft, bool negativeScaleX) => rightPointsLeft != negativeScaleX;

        // JJBPlayerRenderer.FlipX와 같은 규칙으로 이번 프레임 루트 회전을 미리 계산: vx > 0 오른쪽, < 0 왼쪽, 0이면 유지
        // JJBPlayer.Update와 PlayerRenderer.Update 실행 순서가 보장 안 돼서 현재 회전 대신 이 값을 씀
        public static bool RootPointsLeftAfterTurn(float velocityX, bool pointsLeftNow) =>
            velocityX > 0f ? false : velocityX < 0f || pointsLeftNow;

        // 원본 그림은 오른쪽을 봄. side 0이면 호출하지 말 것
        public static bool FlipXToFace(int side, bool mirrored) => (mirrored ? -1 : 1) != (side < 0 ? -1 : 1);
    }
}

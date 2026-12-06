using System;

namespace LDY.BoxMove.Core {
    public static class BoxMoveRules {
        // 입력 부호. |x| < deadZone 이면 0.
        public static int InputSign(float inputX, float deadZone) =>
            Math.Abs(inputX) < Math.Max(0f, deadZone) ? 0 : Math.Sign(inputX);

        // 상대 위치(상자 x - 플레이어 x)로 상자 쪽을 정한다. 데드존 안이면 이전 방향을 그대로 쓴다.
        public static int SideFromOffset(float offsetX, float deadZone, int previousSide) {
            if (Math.Abs(offsetX) < Math.Max(0f, deadZone))
                return previousSide < 0 ? -1 : previousSide > 0 ? 1 : 0;

            return Math.Sign(offsetX);
        }

        // 잡은 상태에서 입력 부호와 상자 쪽으로 push/pull/hold를 고른다.
        public static BoxMoveKind DragKind(int inputSign, int side) {
            if (inputSign == 0 || side == 0)
                return BoxMoveKind.Hold;

            return inputSign == side ? BoxMoveKind.Push : BoxMoveKind.Pull;
        }

        // 부모 회전(Y 180)과 음수 스케일 중 하나만 있으면 그림이 이미 좌우로 뒤집혀 보인다.
        public static bool IsMirrored(bool rightPointsLeft, bool negativeScaleX) => rightPointsLeft != negativeScaleX;

        // JJBPlayerRenderer.FlipX와 같은 규칙으로 이번 프레임 루트 회전(Y 180 = 왼쪽)을 미리 구한다: 속도 x > 0 이면 오른쪽, < 0 이면 왼쪽, 0이면 그대로.
        // JJBPlayer.Update와 PlayerRenderer.Update의 실행 순서가 정해져 있지 않아, 지금 회전 대신 이 값으로 계산한다.
        public static bool RootPointsLeftAfterTurn(float velocityX, bool pointsLeftNow) =>
            velocityX > 0f ? false : velocityX < 0f || pointsLeftNow;

        // 그림이 side 쪽을 보게 하는 flipX. 그림 원본은 오른쪽을 본다. side가 0이면 호출하지 않는다.
        public static bool FlipXToFace(int side, bool mirrored) => (mirrored ? -1 : 1) != (side < 0 ? -1 : 1);
    }
}

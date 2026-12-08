using System;

namespace LDY.Spider {
    // 엔진 참조 없음. 조절 값은 여기 한 곳
    public static class BodyFacing {
        // 원본(spider_body)은 눈이 오른쪽 = 오른쪽을 봄
        public const bool ArtFacesRight = true;

        // 바로 아래에서 좌우로 떨리는 것 방지
        public const float DeadZone = 0.25f;

        // -1 왼쪽, 1 오른쪽, 0 미정
        public static int Next(int current, float targetX, float bodyX, float deadZone) {
            var dx = targetX - bodyX;
            if (Math.Abs(dx) < Math.Max(0f, deadZone))
                return current;
            return dx > 0f ? 1 : -1;
        }

        // 0이면 원본 그대로
        public static bool FlipX(int facing, bool artFacesRight) => facing != 0 && (facing > 0) != artFacesRight;
    }
}

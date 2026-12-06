using System;

namespace LDY.Spider {
    // 거미 몸 그림이 플레이어 쪽을 보게 하는 규칙. 엔진 참조 없음. 조절 값은 여기 한 곳.
    public static class BodyFacing {
        // 몸 그림 원본(spider_body)은 눈이 오른쪽에 있다 = 오른쪽을 본다.
        public const bool ArtFacesRight = true;

        // 플레이어가 몸 x에서 이 거리(월드) 안이면 방향을 바꾸지 않는다(바로 아래에서 좌우로 떨리는 것 방지).
        public const float DeadZone = 0.25f;

        // 바라볼 쪽(-1 왼쪽, 1 오른쪽, 0 아직 모름).
        public static int Next(int current, float targetX, float bodyX, float deadZone) {
            var dx = targetX - bodyX;
            if (Math.Abs(dx) < Math.Max(0f, deadZone))
                return current;
            return dx > 0f ? 1 : -1;
        }

        // 그 쪽을 보게 하는 flipX. 모르면(0) 원본 그대로.
        public static bool FlipX(int facing, bool artFacesRight) => facing != 0 && (facing > 0) != artFacesRight;
    }
}

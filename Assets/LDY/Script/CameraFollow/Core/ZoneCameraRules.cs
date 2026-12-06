using System;

namespace LDY.CameraFollow.Core {
    // 거미 구역 같은 특정 구역에 들어가면 카메라를 조금 확대하고 목표 높이를 옮기는 계산. 엔진 참조 없음.
    public static class ZoneCameraRules {
        // 구역(거미 근처) 안 직교 크기 = 원래 크기(시작할 때 렌즈 값, 2-3은 5) × 이 배율. 1보다 크면 축소(더 넓게 보임).
        public const float ZoomOutFactor = 1.25f;

        // 구역에 들어가고 나올 때 크기·높이가 바뀌는 시간(초).
        public const float TransitionSeconds = 0.6f;

        public static float ZoomedSize(float baseSize) => baseSize * ZoomOutFactor;

        public static bool Inside(float x, float y, float minX, float minY, float maxX, float maxY) {
            return x >= minX && x <= maxX && y >= minY && y <= maxY;
        }

        // 구역 안이면 1로, 밖이면 0으로 duration초에 걸쳐 일정하게 움직이는 가중치.
        public static float Weight(float current, bool inside, float deltaTime, float duration) {
            var target = inside ? 1f : 0f;
            if (duration <= 0f)
                return target;

            var step = deltaTime / duration;
            if (current < target)
                return Math.Min(target, current + step);
            return Math.Max(target, current - step);
        }

        public static float Eased(float weight) {
            var w = Math.Min(1f, Math.Max(0f, weight));
            return w * w * (3f - 2f * w);
        }

        public static float OrthoSize(float baseSize, float zoomSize, float eased) {
            return baseSize + (zoomSize - baseSize) * eased;
        }

        // 평소 따라가기가 정한 카메라 중심 y를 구역 목표 높이로 옮긴다. 플레이어가 화면 아래·위 가장자리(margin)보다 밖으로 나가지는 않게 한다.
        public static float CenterY(float normalY, float zoneCenterY, float eased, float playerY, float halfView, float margin) {
            var y = normalY + (zoneCenterY - normalY) * eased;
            if (eased <= 0f)
                return y;

            var reach = Math.Max(0f, halfView - margin);
            return Math.Min(playerY + reach, Math.Max(playerY - reach, y));
        }

        public static float VisibleBottom(float centerY, float halfView) => centerY - halfView;

        public static float VisibleTop(float centerY, float halfView) => centerY + halfView;
    }
}

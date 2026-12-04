using System;

namespace LDY.CameraFollow.Core {
    // 거미 구역 같은 특정 구역에 들어가면 카메라를 조금 확대하고 목표 높이를 옮기는 계산. 엔진 참조 없음.
    public static class ZoneCameraRules {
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

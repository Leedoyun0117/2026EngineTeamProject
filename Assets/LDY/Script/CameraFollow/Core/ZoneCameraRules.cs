using System;

namespace LDY.CameraFollow.Core {
    // 특정 구역(거미 등) 진입 시 줌아웃 + 목표 높이 이동 계산. 엔진 참조 없음
    public static class ZoneCameraRules {
        // 구역 안 직교 크기 = 시작 렌즈 값(2-3은 5) × 배율. 1보다 크면 더 넓게 보임
        public const float ZoomOutFactor = 1.25f;

        // 진입·이탈 시 크기·높이 전환 시간(초)
        public const float TransitionSeconds = 0.6f;

        public static float ZoomedSize(float baseSize) => baseSize * ZoomOutFactor;

        public static bool Inside(float x, float y, float minX, float minY, float maxX, float maxY) {
            return x >= minX && x <= maxX && y >= minY && y <= maxY;
        }

        // 안이면 1, 밖이면 0으로 duration초에 걸쳐 등속 이동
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

        // 평소 추적 결과의 중심 y를 구역 목표 높이로 이동. 플레이어가 화면 위·아래 margin 밖으로 나가지 않게 제한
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

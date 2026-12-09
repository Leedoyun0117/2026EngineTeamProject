using System;

namespace LDY.CameraFollow.Core {
    public static class AxisSmoothing {
        // Mathf.SmoothDamp와 같은 식. 목표를 지나치지 않음
        public static float SmoothDamp(float current, float target, ref float velocity, float smoothTime,
            float maxSpeed, float dt) {
            if (dt <= 0f)
                return current;
            if (smoothTime <= 0f) {
                velocity = 0f;
                return target;
            }

            smoothTime = Math.Max(0.0001f, smoothTime);
            var omega = 2f / smoothTime;
            var x = omega * dt;
            var exp = 1f / (1f + x + 0.48f * x * x + 0.235f * x * x * x);
            var change = current - target;
            var originalTarget = target;
            var maxChange = maxSpeed * smoothTime;
            change = Math.Max(-maxChange, Math.Min(change, maxChange));
            target = current - change;

            var temp = (velocity + omega * change) * dt;
            velocity = (velocity - omega * temp) * exp;
            var output = target + (change + temp) * exp;

            if (originalTarget - current > 0f == output > originalTarget) {
                output = originalTarget;
                velocity = (output - originalTarget) / dt;
            }

            return output;
        }

        // 1/ppu 격자 반올림, 범위를 넘으면 범위 안쪽 격자로
        public static float PixelSnap(float value, int pixelsPerUnit, AxisRange range) {
            if (pixelsPerUnit <= 0)
                return value;
            var snapped = (float)Math.Round(value * pixelsPerUnit) / pixelsPerUnit;
            if (range.Max - range.Min < 1f / pixelsPerUnit)
                return snapped;
            if (snapped > range.Max)
                return (float)Math.Floor(range.Max * pixelsPerUnit) / pixelsPerUnit;
            if (snapped < range.Min)
                return (float)Math.Ceiling(range.Min * pixelsPerUnit) / pixelsPerUnit;
            return snapped;
        }

        // 추적 중 스냅. 카메라 = 스냅(앵커) - 스냅(앵커 - 카메라)
        // 결과가 1/ppu 격자 위 + 앵커(그림 스냅 위치)와의 간격이 정수 px라서
        // 같은 속도로 움직이는 동안 화면 속 플레이어가 1px씩 앞뒤로 흔들리지 않음
        // 범위 밖이면 일반 PixelSnap으로
        public static float FollowSnap(float camera, float anchor, int pixelsPerUnit, AxisRange range) {
            if (pixelsPerUnit <= 0)
                return camera;
            var gap = Math.Round(((double)anchor - camera) * pixelsPerUnit);
            var snapped = (float)((Math.Round((double)anchor * pixelsPerUnit) - gap) / pixelsPerUnit);
            if (snapped > range.Max || snapped < range.Min)
                return PixelSnap(camera, pixelsPerUnit, range);
            return snapped;
        }
    }
}

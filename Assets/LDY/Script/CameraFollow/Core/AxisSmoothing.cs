using System;

namespace LDY.CameraFollow.Core {
    public static class AxisSmoothing {
        // Unity Mathf.SmoothDamp와 같은 식. 목표를 지나치지 않는다.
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

        // 1/ppu 격자로 반올림하되 범위를 넘으면 범위 안쪽 격자로 옮긴다.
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
    }
}

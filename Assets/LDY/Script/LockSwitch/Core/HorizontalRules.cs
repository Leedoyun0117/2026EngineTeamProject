using System;

namespace LDY.LockSwitch.Core {
    // 회전 발판 Z 각도 판정. Transform 각도만 보고 팀원 코드 private 상태는 안 봄
    public static class HorizontalRules {
        // (-180, 180] 정규화
        public static float Wrap180(float degrees) {
            var d = degrees % 360f;
            if (d > 180f) d -= 360f;
            else if (d <= -180f) d += 360f;
            return d;
        }

        // 가장 가까운 수평(0°/180°)까지 차이(0~90)
        public static float DistanceToHorizontal(float degrees) {
            var d = Math.Abs(Wrap180(degrees));
            return Math.Min(d, 180f - d);
        }

        public static bool IsHorizontal(float degrees, float toleranceDegrees) =>
            DistanceToHorizontal(degrees) <= Math.Max(0f, toleranceDegrees);

        // 0~180, 360° 경계를 넘어도 작은 쪽
        public static float AngleGap(float a, float b) => Math.Abs(Wrap180(a - b));
    }
}

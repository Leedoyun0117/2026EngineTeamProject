using System;

namespace LDY.LockSwitch.Core {
    // 회전 발판의 Z 각도(도)를 읽는 규칙. Transform 각도만 보고 팀원 코드의 private 상태는 보지 않는다.
    public static class HorizontalRules {
        // 각도를 (-180, 180]로 만든다.
        public static float Wrap180(float degrees) {
            var d = degrees % 360f;
            if (d > 180f) d -= 360f;
            else if (d <= -180f) d += 360f;
            return d;
        }

        // 가장 가까운 수평(0° 또는 180°)까지의 각도 차(0~90).
        public static float DistanceToHorizontal(float degrees) {
            var d = Math.Abs(Wrap180(degrees));
            return Math.Min(d, 180f - d);
        }

        public static bool IsHorizontal(float degrees, float toleranceDegrees) =>
            DistanceToHorizontal(degrees) <= Math.Max(0f, toleranceDegrees);

        // 두 각도 사이의 차(0~180). 360° 경계를 넘어도 작게 나온다.
        public static float AngleGap(float a, float b) => Math.Abs(Wrap180(a - b));
    }
}

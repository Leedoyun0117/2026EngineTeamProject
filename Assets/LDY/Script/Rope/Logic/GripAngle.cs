using UnityEngine;

namespace LDY.Script {
    public static class GripAngle {
        // 도트 스프라이트라 부드럽게 돌면 어색해서 step도 단위로 끊음. 결과는 라디안
        public static float Snap(float radians, float stepDegrees, float maxDegrees) {
            var limit = Mathf.Max(maxDegrees, 0f);
            var degrees = Mathf.Clamp(radians * Mathf.Rad2Deg, -limit, limit);
            if (stepDegrees > 0f)
                degrees = Mathf.Clamp(Mathf.Round(degrees / stepDegrees) * stepDegrees, -limit, limit);

            return degrees * Mathf.Deg2Rad;
        }
    }
}

using UnityEngine;

namespace LDY.Script {
    // Target: 목표 월드 위치, Distance: 손 → 발 줄 위 거리
    public readonly struct FootPin {
        public readonly Vector2 Target;
        public readonly float Distance;

        public FootPin(Vector2 target, float distance) {
            Target = target;
            Distance = distance;
        }
    }
}

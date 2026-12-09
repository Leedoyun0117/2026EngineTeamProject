using UnityEngine;

namespace LDY.Script {
    // 거리 범위를 총길이 안으로 제한해서 꼬리가 항상 남게
    public static class RopeLengthLimits {
        private const float MaxLengthRatio = 0.8f;

        public static PendulumTuning Apply(PendulumTuning tuning, float totalLength) {
            tuning.maxLength = Mathf.Min(tuning.maxLength, totalLength * MaxLengthRatio);
            tuning.minLength = Mathf.Min(tuning.minLength, tuning.maxLength);
            return tuning;
        }
    }
}

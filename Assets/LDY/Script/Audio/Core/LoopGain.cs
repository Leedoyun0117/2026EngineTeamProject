namespace LDY.Audio.Core {
    // 루프 효과음 음량 계산(순수). SfxLoop·벌집·이동 사운드가 쓴다.
    public static class LoopGain {
        // 현재 배율을 목표 쪽으로 옮긴다. fadeIn/fadeOut은 0↔1 전체를 가는 데 걸리는 초. 0 이하면 즉시.
        public static float Step(float current, float target, float dt, float fadeIn, float fadeOut) {
            if (dt <= 0f)
                return current;

            var rising = target > current;
            var seconds = rising ? fadeIn : fadeOut;
            if (seconds <= 0f)
                return target;

            var step = dt / seconds;
            return rising ? Min(current + step, target) : Max(current - step, target);
        }

        // 가까울수록 1, maxDistance 이상이면 0(선형).
        public static float ByDistance(float distance, float maxDistance) {
            if (maxDistance <= 0f || distance >= maxDistance)
                return 0f;
            return distance <= 0f ? 1f : 1f - distance / maxDistance;
        }

        // 이동 사운드: 접지 + 수평 속도 절댓값이 기준보다 클 때만.
        public static bool IsMoving(bool grounded, float velocityX, float threshold) =>
            grounded && (velocityX > threshold || velocityX < -threshold);

        private static float Min(float a, float b) => a < b ? a : b;
        private static float Max(float a, float b) => a > b ? a : b;
    }
}

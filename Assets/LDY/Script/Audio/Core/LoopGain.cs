namespace LDY.Audio.Core {
    // 루프 SFX 음량 계산. SfxLoop·벌집·이동 사운드 공용
    public static class LoopGain {
        // fadeIn/fadeOut = 0↔1 전체 소요 초. 0 이하면 즉시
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

        // 선형 감쇠, maxDistance 이상이면 0
        public static float ByDistance(float distance, float maxDistance) {
            if (maxDistance <= 0f || distance >= maxDistance)
                return 0f;
            return distance <= 0f ? 1f : 1f - distance / maxDistance;
        }

        // 접지 + |수평 속도| > 기준일 때만
        public static bool IsMoving(bool grounded, float velocityX, float threshold) =>
            grounded && (velocityX > threshold || velocityX < -threshold);

        private static float Min(float a, float b) => a < b ? a : b;
        private static float Max(float a, float b) => a > b ? a : b;
    }
}

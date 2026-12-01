namespace LDY.PlayerMotion.Core {
    public static class GravityRule {
        public static float Multiplier(bool grounded, float velocityY, in MotionTuning t) {
            if (grounded)
                return 1f;
            if (velocityY < 0f)
                return t.FallGravityMultiplier;
            if (velocityY < t.ApexSpeedThreshold)
                return t.ApexGravityMultiplier;
            return 1f;
        }

        public static float Acceleration(bool grounded, float velocityY, in MotionTuning t) =>
            t.Launch.Gravity * Multiplier(grounded, velocityY, t);

        public static float ClampFall(float velocityY, float maxFallSpeed) =>
            velocityY < -maxFallSpeed ? -maxFallSpeed : velocityY;
    }
}

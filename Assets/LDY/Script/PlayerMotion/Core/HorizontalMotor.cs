namespace LDY.PlayerMotion.Core {
    public static class HorizontalMotor {
        public static float Step(float current, float input, bool grounded, float dt, in MotionTuning t) {
            var target = Clamp(input, -1f, 1f) * t.MaxSpeed;
            var speedingUp = Abs(target) > Abs(current) && (current == 0f || (current > 0f) == (target > 0f));
            var rate = Rate(t.MaxSpeed, speedingUp ? t.AccelTime : t.DecelTime);
            if (!grounded)
                rate *= t.AirAccelMultiplier;

            return MoveTowards(current, target, rate * dt);
        }

        private static float Rate(float speed, float time) => time <= 0f ? float.PositiveInfinity : speed / time;

        private static float MoveTowards(float current, float target, float maxDelta) {
            var delta = target - current;
            return Abs(delta) <= maxDelta ? target : current + (delta > 0f ? maxDelta : -maxDelta);
        }

        private static float Abs(float v) => v < 0f ? -v : v;
        private static float Clamp(float v, float min, float max) => v < min ? min : v > max ? max : v;
    }
}

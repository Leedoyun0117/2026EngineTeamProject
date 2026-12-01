using LDY.PlayerMotion.Core;
using NUnit.Framework;

namespace LDY.Tests.PlayerMotion {
    public sealed class HorizontalMotorTests {
        private const float Dt = 0.01f;
        private static readonly MotionTuning T = MotionTuning.Default;

        private static float Run(float start, float input, bool grounded, int steps) {
            var v = start;
            for (var i = 0; i < steps; i++)
                v = HorizontalMotor.Step(v, input, grounded, Dt, T);
            return v;
        }

        private static int Steps(float seconds) => (int)System.Math.Round(seconds / Dt);

        [Test]
        public void Accelerates_ToMaxExactlyAtAccelTime() {
            var n = Steps(T.AccelTime);
            Assert.That(Run(0f, 1f, true, n - 1), Is.LessThan(T.MaxSpeed - 0.1f));
            Assert.That(Run(0f, 1f, true, n), Is.EqualTo(T.MaxSpeed).Within(1e-4f));
        }

        [Test]
        public void Decelerates_ToZeroExactlyAtDecelTime() {
            var n = Steps(T.DecelTime);
            Assert.That(Run(T.MaxSpeed, 0f, true, n - 1), Is.GreaterThan(0.1f));
            Assert.That(Run(T.MaxSpeed, 0f, true, n), Is.EqualTo(0f).Within(1e-4f));
        }

        [Test]
        public void Accelerates_LeftSymmetric() {
            Assert.That(Run(0f, -1f, true, Steps(T.AccelTime)), Is.EqualTo(-T.MaxSpeed).Within(1e-4f));
        }

        [Test]
        public void Air_UsesAirMultiplier() {
            var v = Run(0f, 1f, false, Steps(T.AccelTime));
            Assert.That(v, Is.EqualTo(T.MaxSpeed * T.AirAccelMultiplier).Within(1e-3f));
        }

        [Test]
        public void Turnaround_UsesDecelRateUntilZero() {
            var v = HorizontalMotor.Step(T.MaxSpeed, -1f, true, Dt, T);
            Assert.That(v, Is.EqualTo(T.MaxSpeed - T.MaxSpeed / T.DecelTime * Dt).Within(1e-4f));
        }

        [Test]
        public void NeverExceedsMaxSpeed() {
            Assert.That(Run(0f, 3f, true, 100), Is.EqualTo(T.MaxSpeed).Within(1e-4f));
        }
    }
}

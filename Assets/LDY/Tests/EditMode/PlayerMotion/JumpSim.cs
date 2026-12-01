using System;
using LDY.PlayerMotion.Core;

namespace LDY.Tests.PlayerMotion {
    // Rigidbody2D와 같은 순서로 적분한다: 속도 갱신 → 위치 갱신.
    internal sealed class JumpSim {
        public const float Dt = 0.02f;

        private readonly JumpController _controller = new JumpController();
        private readonly MotionTuning _t;

        public JumpSim(MotionTuning t) {
            _t = t;
        }

        public float Y { get; private set; }
        public float Vy { get; private set; }
        public bool Grounded { get; private set; } = true;
        public float Peak { get; private set; }
        public float PeakTime { get; private set; }
        public float Time { get; private set; }

        public void Press() => _controller.Press();

        public JumpStep Step(bool held) {
            var step = _controller.Tick(Dt, Grounded, Vy, held, true, _t);
            var accel = GravityRule.Acceleration(step.Grounded, step.VelocityY, _t);
            Vy = GravityRule.ClampFall(step.VelocityY, _t.MaxFallSpeed) - accel * Dt;
            Y += Vy * Dt;
            Time += Dt;
            if (Y <= 0f) {
                Y = 0f;
                Vy = Math.Max(Vy, 0f);
                Grounded = true;
            }
            else {
                Grounded = false;
            }

            if (Y > Peak) {
                Peak = Y;
                PeakTime = Time;
            }

            return step;
        }

        public float JumpAndLand(Func<int, bool> heldAtTick, int maxTicks = 200) {
            Press();
            for (var i = 0; i < maxTicks; i++) {
                Step(heldAtTick(i));
                if (i > 0 && Grounded)
                    break;
            }

            return Peak;
        }
    }
}

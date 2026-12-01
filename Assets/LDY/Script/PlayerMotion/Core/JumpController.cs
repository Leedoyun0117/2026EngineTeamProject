namespace LDY.PlayerMotion.Core {
    public readonly struct JumpStep {
        public JumpStep(bool grounded, bool jumped, float velocityY) {
            Grounded = grounded;
            Jumped = jumped;
            VelocityY = velocityY;
        }

        public bool Grounded { get; }
        public bool Jumped { get; }
        public float VelocityY { get; }
    }

    // 코요테 타임, 점프 버퍼, 가변 점프. 시간은 Tick에 넘긴 dt로만 흐른다.
    public sealed class JumpController {
        public const float GroundIgnoreAfterJump = 0.08f;
        private const float Epsilon = 1e-4f;

        private float _sincePressed = float.PositiveInfinity;
        private float _sinceGrounded = float.PositiveInfinity;
        private float _sinceJump = float.PositiveInfinity;
        private bool _cutDone;

        public bool IsRising { get; private set; }
        public bool HasPendingJump => _sincePressed < float.PositiveInfinity;

        public void Press() => _sincePressed = 0f;

        public void ClearPending() => _sincePressed = float.PositiveInfinity;

        public JumpStep Tick(float dt, bool groundContact, float velocityY, bool held, bool allowJump,
            in MotionTuning t) {
            var grounded = groundContact && _sinceJump >= GroundIgnoreAfterJump;
            if (grounded)
                _sinceGrounded = 0f;

            var jumped = false;
            if (allowJump && _sincePressed <= t.JumpBufferTime + Epsilon && _sinceGrounded <= t.CoyoteTime + Epsilon) {
                var launch = t.Launch;
                velocityY = JumpPhysics.StepCompensated(launch.Velocity, launch.Gravity, dt);
                _sincePressed = float.PositiveInfinity;
                _sinceGrounded = float.PositiveInfinity;
                _sinceJump = 0f;
                _cutDone = false;
                IsRising = true;
                grounded = false;
                jumped = true;
            }
            else if (IsRising) {
                if (velocityY <= 0f || grounded) {
                    IsRising = false;
                }
                else if (!held && !_cutDone) {
                    velocityY *= t.JumpCutMultiplier;
                    _cutDone = true;
                }
            }

            _sincePressed += dt;
            _sinceGrounded += dt;
            _sinceJump += dt;
            return new JumpStep(grounded, jumped, velocityY);
        }
    }
}

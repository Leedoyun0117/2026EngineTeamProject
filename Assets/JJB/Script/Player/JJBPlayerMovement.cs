using LDY.PlayerMotion;
using LDY.PlayerMotion.Core;
using UnityEngine;

namespace JJB.Script.Player
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class JJBPlayerMovement : MonoBehaviour, IMotionReadout
    {
        [SerializeField] private PlayerMoveSettings settings;

        private JJBPlayerJump _jump;

        public bool IsPlayObj { get; private set; } = true;
        public Rigidbody2D Rb { get; private set; }

        public Vector2 Velocity => Rb.linearVelocity;
        public bool IsGrounded => _jump != null && _jump.IsGrounded;
        public bool IsControlled => IsPlayObj && Rb.simulated;
        public bool IsJumpRising => _jump != null && _jump.IsRising;
        public Rigidbody2D Body => Rb;
        public PlayerMoveSettings Settings => PlayerMoveSettings.Resolve(settings);

        private void Awake()
        {
            Rb = GetComponent<Rigidbody2D>();
            _jump = GetComponent<JJBPlayerJump>();
        }

        private void OnEnable()
        {
            MotionReadouts.Add(this);
        }

        private void OnDisable()
        {
            MotionReadouts.Remove(this);
        }

        public void Move(float direction)
        {
            Rb.linearVelocityX = Settings.MaxSpeed * direction;
        }

        public void Drive(float input)
        {
            var s = Settings;
            var dt = Time.fixedDeltaTime;
            var grounded = IsGrounded;
            var vx = HorizontalMotor.Step(Rb.linearVelocityX, input, grounded, dt, s.Tuning);

            if (grounded)
            {
                var limited = _jump.Ground.LimitSide(vx, dt, s.StepTolerance);
                if (limited != vx)
                {
                    vx = limited;
                    var supportVy = _jump.Ground.Last.SupportVelocityY;
                    if (Rb.linearVelocityY > supportVy)
                        Rb.linearVelocityY = supportVy;
                }
            }

            Rb.linearVelocityX = vx;
        }

        public void SetPlay(bool play)
        {
            IsPlayObj = play;
        }
    }
}

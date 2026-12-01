using LDY.PlayerMotion;
using LDY.PlayerMotion.Core;
using UnityEngine;

namespace JJB.Script.Player
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class JJBPlayerJump : MonoBehaviour
    {
        [SerializeField] private PlayerMoveSettings settings;

        [Header("Ground Check")] 
        [SerializeField] private Transform groundCheck;
        [SerializeField] private Vector2 groundCheckSize;
        [SerializeField] private LayerMask groundLayer;

        private readonly JumpController _controller = new JumpController();
        private Rigidbody2D _rb;
        private GravityBody _gravity;

        public bool IsGrounded { get; private set; }
        public bool IsRising => _controller.IsRising;
        internal GroundSensor Ground { get; private set; }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            Ground = new GroundSensor(_rb);
            _gravity = new GravityBody(_rb);
        }

        public void RequestJump()
        {
            _controller.Press();
        }

        public void Tick(bool isJumpHeld)
        {
            var s = PlayerMoveSettings.Resolve(settings);
            var tuning = s.Tuning;
            var contact = Ground.Sense(s.StandableLayers | groundLayer, s.MinGroundNormalY);
            var step = _controller.Tick(Time.fixedDeltaTime, contact.Grounded, _rb.linearVelocityY, isJumpHeld,
                enabled, tuning);

            IsGrounded = step.Grounded;
            _rb.linearVelocityY = step.VelocityY;
            _gravity.Apply(IsGrounded, tuning);
        }

        private void OnDisable()
        {
            _controller.ClearPending();
        }

        private void OnDrawGizmos()
        {
            if (groundCheck == null)
                return;

            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(groundCheck.position, groundCheckSize);
        }
    }
}

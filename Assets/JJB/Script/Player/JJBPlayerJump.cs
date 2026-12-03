using LDY.PlayerMotion;
using LDY.PlayerMotion.Core;
using UnityEngine;

namespace JJB.Script.Player
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class JJBPlayerJump : MonoBehaviour
    {
        [SerializeField] private PlayerMoveSettings settings;
        
        [SerializeField] private float coyoteTime = 0.12f;

        [Header("Ground Check")] 
        [SerializeField] private Transform groundCheck;
        [SerializeField] private Vector2 groundCheckSize;
        [SerializeField] private LayerMask groundLayer;

        private readonly JumpController _controller = new JumpController();
        private Rigidbody2D _rb;
        private GravityBody _gravity;
        private float _coyoteTimer;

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
            float dt = Time.fixedDeltaTime;
            var s = PlayerMoveSettings.Resolve(settings);
            var tuning = s.Tuning;
            var contact = Ground.Sense(s.StandableLayers | groundLayer, s.MinGroundNormalY);
            bool effectiveGrounded = UpdateCoyoteTime(contact.Grounded, dt);
            var step = 
                _controller.Tick(dt, effectiveGrounded, _rb.linearVelocityY, isJumpHeld, enabled, tuning);
            
            if (_controller.IsRising)
                _coyoteTimer = 0f;
            
            IsGrounded = contact.Grounded && step.Grounded;
            _rb.linearVelocityY = step.VelocityY;
            _gravity.Apply(IsGrounded, tuning);
        }
        
        private bool UpdateCoyoteTime(bool grounded, float dt)
        {
            if (grounded && !_controller.IsRising)
            {
                _coyoteTimer = coyoteTime;
                return true;
            }

            _coyoteTimer = Mathf.Max(0f, _coyoteTimer - dt);
            return _coyoteTimer > 0f;
        }

        private void OnDisable()
        {
            _coyoteTimer = 0f;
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

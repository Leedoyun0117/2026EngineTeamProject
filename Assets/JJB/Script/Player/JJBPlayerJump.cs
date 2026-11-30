using UnityEngine;

namespace JJB.Script.Player
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class JJBPlayerJump : MonoBehaviour
    {
        [Header("Jump")] [SerializeField] private float jumpForce = 6f;

        [Header("Short Jump")] [SerializeField]
        private float shortJumpThreshold = 0.1f;

        [SerializeField] private float shortJumpMultiplier = 0.45f;

        [Header("No Gravity")] [SerializeField]
        private float baseGravityScale = 3f;

        [SerializeField] private float fallGravityMultiplier = 2.2f;
        [SerializeField] private float maxFallSpeed = 18f;

        [Header("Coyote & Buffer")] [SerializeField]
        private float coyoteTime = 0.12f;

        [SerializeField] private float jumpBufferTime = 0.12f;

        [Header("Ground Check")] [SerializeField]
        private Transform groundCheck;

        [SerializeField] private Vector2 groundCheckSize;
        [SerializeField] private LayerMask groundLayer;

        private Rigidbody2D _rb;

        private float _coyoteTimer;
        private float _jumpBufferTimer;

        private bool _isJumpCutReady;
        private float _jumpElapsedTime;

        public bool IsGrounded { get; private set; }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
        }

        public void RequestJump()
        {
            _jumpBufferTimer = jumpBufferTime;
        }

        public void Tick(bool isJumpHeld)
        {
            var dt = Time.fixedDeltaTime;

            CheckGround();
            UpdateTimers(dt);
            ProcessJumpCut(isJumpHeld, dt);
            ProcessJump();
            ApplyGravity();
        }

        private void CheckGround()
        {
            if (groundCheck == null)
            {
                IsGrounded = false;
                return;
            }

            IsGrounded =
                _rb.linearVelocityY <= 0.01f &&
                Physics2D.OverlapBox(
                    groundCheck.position,
                    groundCheckSize,
                    0f,
                    groundLayer
                ) != null;
        }

        private void UpdateTimers(float dt)
        {
            if (IsGrounded)
                _coyoteTimer = coyoteTime;
            else
                _coyoteTimer -= dt;

            _jumpBufferTimer -= dt;
        }

        private void ProcessJump()
        {
            if (_jumpBufferTimer <= 0f || _coyoteTimer <= 0f)
                return;

            _rb.AddForce(Vector2.up * jumpForce, ForceMode2D.Impulse);

            _jumpBufferTimer = 0f;
            _coyoteTimer = 0f;
            _jumpElapsedTime = 0f;
            _isJumpCutReady = true;

            IsGrounded = false;
        }

        private void ProcessJumpCut(bool isJumpHeld, float dt)
        {
            if (!_isJumpCutReady)
                return;

            _jumpElapsedTime += dt;

            if (!isJumpHeld && _rb.linearVelocityY > 0f)
            {
                if (_jumpElapsedTime <= shortJumpThreshold)
                {
                    var cutForce = _rb.linearVelocityY * (1f - shortJumpMultiplier) * _rb.mass;
                    _rb.AddForce(Vector2.down * cutForce, ForceMode2D.Impulse);
                }

                _isJumpCutReady = false;
                return;
            }

            if (_jumpElapsedTime > shortJumpThreshold || _rb.linearVelocityY <= 0f)
                _isJumpCutReady = false;
        }

        private void ApplyGravity()
        {
            _rb.gravityScale = _rb.linearVelocityY < 0f
                ? baseGravityScale * fallGravityMultiplier
                : baseGravityScale;
        }

        private void OnDrawGizmos()
        {
            if (groundCheck == null)
                return;

            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(groundCheck.position, groundCheckSize);
            Gizmos.color = Color.wheat;
        }
    }
}
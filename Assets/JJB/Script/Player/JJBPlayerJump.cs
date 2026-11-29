using UnityEngine;

namespace JJB.Script.Player
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class JJBPlayerJump : MonoBehaviour
    {
        [Header("Jump")]
        [SerializeField] private float jumpSpeed = 8f;
        [SerializeField] private float jumpHoldForce = 20f;
        [SerializeField] private float jumpHoldTime = 0.15f;
        [SerializeField] private float coyoteTime = 0.12f;
        [SerializeField] private float jumpBufferTime = 0.12f;
        
        [Header("Ground Check")]
        [SerializeField] private Transform groundCheck;
        [SerializeField] private Vector2 groundCheckSize;
        [SerializeField] private LayerMask groundLayer;

        [Header("Gravity")]
        [SerializeField] private float riseGravityMultiplier = 1.5f;
        [SerializeField] [Min(1f)] private float jumpCutMultiplier = 2f;
        [SerializeField] [Min(1f)] private float fallGravityMultiplier = 2.5f;
        [SerializeField] [Min(0f)] private float maxFallSpeed = 20f;

        private Rigidbody2D _rb;

        private float _baseGravityScale;
        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private float _jumpHoldTimer;
        
        private bool _isJumpHolding;
        private bool _isJumpCut;
        private bool _wasJumpHeld;

        public bool IsGrounded { get; private set; }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _baseGravityScale = _rb.gravityScale;
        }

        private void OnDisable()
        {
            _coyoteTimer = 0f;
            _jumpBufferTimer = 0f;
            _jumpHoldTimer = 0f;

            _isJumpHolding = false;
            _isJumpCut = false;
            IsGrounded = false;

            if (_rb != null)
                _rb.gravityScale = _baseGravityScale;
        }


        public void RequestJump()
        {
            _jumpBufferTimer = jumpBufferTime;
        }

        public void ReleaseJump()
        {
            _isJumpHolding = false;
            
            if (_rb.linearVelocityY > 0f)
                _isJumpCut = true;
        }

        public void Tick(bool isJumpHeld)
        {
            float deltaTime = Time.fixedDeltaTime;

            CheckGround();
            UpdateTimers(deltaTime);
            ProcessJump();
            if (_wasJumpHeld && !isJumpHeld)
                ReleaseJump();

            UpdateJumpHold(isJumpHeld);

            ApplyGravity();

            _wasJumpHeld = isJumpHeld;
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

        private void UpdateTimers(float deltaTime)
        {
            if (IsGrounded)
            {
                _coyoteTimer = coyoteTime;
                _isJumpCut = false;
            }
            else
            {
                _coyoteTimer -= deltaTime;
            }

            _jumpBufferTimer -= deltaTime;
        }

        private void ProcessJump()
        {
            if (_jumpBufferTimer <= 0f || _coyoteTimer <= 0f)
                return;

            _rb.linearVelocityY = jumpSpeed;

            _jumpBufferTimer = 0f;
            _coyoteTimer = 0f;

            _jumpHoldTimer = 0f;
            _isJumpHolding = true;
            _isJumpCut = false;

            IsGrounded = false;
        }
        
        private void UpdateJumpHold(bool isJumpHeld)
        {
            if (!_isJumpHolding)
                return;

            if (!isJumpHeld || _jumpHoldTimer >= jumpHoldTime || _rb.linearVelocityY <= 0f)
            {
                _isJumpHolding = false;
                return;
            }

            _jumpHoldTimer += Time.fixedDeltaTime;
            _rb.AddForce(Vector2.up * jumpHoldForce, ForceMode2D.Force);
        }

        private void ApplyGravity()
        {
            float velocityY = _rb.linearVelocityY;

            if (velocityY < 0f)
            {
                _rb.gravityScale = _baseGravityScale * fallGravityMultiplier;

                if (velocityY < -maxFallSpeed)
                    _rb.linearVelocityY = -maxFallSpeed;
            }
            else if (_isJumpCut && velocityY > 0f)
            {
                _rb.gravityScale = _baseGravityScale * jumpCutMultiplier;
            }
            else
            {
                _rb.gravityScale = _baseGravityScale * riseGravityMultiplier;
            }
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

using UnityEngine;

namespace JJB.Script.Player
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class JJBPlayerJump : MonoBehaviour
    {
        [Header("Jump")]
        [SerializeField] private float jumpForce = 6f;
        
        [Header("Coyote & Buffer")]
        [SerializeField] private float coyoteTime = 0.12f;
        [SerializeField] private float jumpBufferTime = 0.12f;
        
        [Header("Ground Check")]
        [SerializeField] private Transform groundCheck;
        [SerializeField] private Vector2 groundCheckSize;
        [SerializeField] private LayerMask groundLayer;
        
        private Rigidbody2D _rb;

        private float _coyoteTimer;
        private float _jumpBufferTimer;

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
            float dt = Time.fixedDeltaTime;

            CheckGround();
            UpdateTimers(dt);
            ProcessJump();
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

            _rb.AddForce(
                Vector2.up * jumpForce,
                ForceMode2D.Impulse
            );

            _jumpBufferTimer = 0f;
            _coyoteTimer = 0f;

            IsGrounded = false;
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

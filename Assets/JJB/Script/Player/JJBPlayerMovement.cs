using UnityEngine;

namespace JJB.Script.Player
{ 
    [RequireComponent(typeof(Rigidbody2D))]
    public class JJBPlayerMovement : MonoBehaviour 
    {
        [Header("Move")]
        [SerializeField] [Min(0f)] private float moveSpeed = 6f;

        [Header("Acceleration")]
        [SerializeField] [Min(0f)] private float groundAcceleration = 60f;
        [SerializeField] [Min(0f)] private float groundDeceleration = 70f;

        [Header("Air Control")]
        [SerializeField] [Min(0f)] private float airAcceleration = 35f;
        [SerializeField] [Min(0f)] private float airDeceleration = 25f;
        
        public bool IsPlayObj { get; private set; } = true;
        public Rigidbody2D Rb { get; private set; }

        private void Awake() 
        {
            Rb = GetComponent<Rigidbody2D>();
        }

        public void Move(float direction, bool isGrounded) 
        {
            if (!IsPlayObj) return;
            
            float targetSpeed = direction * moveSpeed;
            float acceleration;

            if (isGrounded)
            {
                acceleration = Mathf.Abs(direction) > 0.01f
                    ? groundAcceleration
                    : groundDeceleration;
            }
            else
            {
                acceleration = Mathf.Abs(direction) > 0.01f
                    ? airAcceleration
                    : airDeceleration;
            }

            float speedDifference = targetSpeed - Rb.linearVelocityX;
            float movement = speedDifference * acceleration;
            Rb.AddForce(Vector2.right * movement, ForceMode2D.Force);
        }

        public void SetPlay(bool play)
        {
            IsPlayObj = play;
        }
    }
}
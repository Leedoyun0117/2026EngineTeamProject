using UnityEngine;

namespace JJB.Script.Player
{ 
    [RequireComponent(typeof(Rigidbody2D))]
    public class JJBPlayerMovement : MonoBehaviour 
    {
        [Header("Move")]
        [SerializeField] [Min(0f)] private float moveSpeed = 6f;
        
        public bool IsPlayObj { get; private set; } = true;
        public Rigidbody2D Rb { get; private set; }

        private void Awake() 
        {
            Rb = GetComponent<Rigidbody2D>();
        }

        public void Move(float direction) 
        {
            Rb.linearVelocityX = moveSpeed * direction;
        }

        public void SetPlay(bool play)
        {
            IsPlayObj = play;
        }
    }
}
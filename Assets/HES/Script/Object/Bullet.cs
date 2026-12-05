using System;
using LDY.Death;
using LDY.Script;
using UnityEngine;

namespace HES.Script.Object {
    public class Bullet : MonoBehaviour {
        [SerializeField] private float speed;
        [SerializeField] private LayerMask whatIsGround;
        
        private Rigidbody2D _rb;

        private void Awake() {
            _rb = GetComponent<Rigidbody2D>();  
        }

        private void OnEnable() {
            _rb.linearVelocity = transform.right * speed;
        }

        private void OnCollisionEnter2D(Collision2D other)
        {
            if(other.gameObject.CompareTag("Visible")) 
            {
                Destroy(gameObject);
            }
            
            if(other.gameObject.CompareTag("Invisible"))
            {
                Destroy(gameObject);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Glass")) {
                Destroy(gameObject);
                Destroy(other.gameObject);
            }

            if (other.CompareTag("Player")) {
                var pd = other.GetComponent<PlayerDeath>();
                pd.Die(DeathCause.Trap);
            }
            
            if (other.CompareTag("Finish"))
            {
                Destroy(gameObject);
            }
        }

        private void FixedUpdate() {
            var hit = Physics2D.OverlapCircle(transform.position, 0.13f, whatIsGround);
            if (!hit) return;
            Destroy(gameObject);
        }   
    }
}
using UnityEngine;

namespace HES.Script.Object {
    public class Bullet : MonoBehaviour {
        [SerializeField] private float speed;
        private Rigidbody2D _rb;

        private void Awake() {
            _rb = GetComponent<Rigidbody2D>();
        }

        private void OnEnable() {
            _rb.linearVelocity = transform.right * speed;
        }
        
        private void OnCollisionEnter2D(Collision2D other)
        {
            if (other.gameObject.CompareTag("Glass")) {
                Destroy(gameObject);
                Destroy(other.gameObject);
            }
            if (other.gameObject.CompareTag("Finish"))
            {
                Destroy(gameObject);
            }
        }
    }
}
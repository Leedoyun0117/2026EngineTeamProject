using DG.Tweening;
using UnityEngine;

namespace JJB.Script.MovingBlock
{
    public class BaseMovingBlock : MonoBehaviour
    {
        [Header("Move")]
        [SerializeField] private Vector2 moveDir = Vector2.right;
        [SerializeField] private float moveSpeed = 3f;

        private Vector2 _dir;
        private void Awake()
        {
            _dir = moveDir.normalized;
        }

        private void Update()
        {
            Move(Time.deltaTime);
        }

        private void Move(float dt)
        {
            transform.position += (Vector3)(_dir * (moveSpeed * dt));
        }


        private void Reverse()
        {
            _dir *= -1f;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Reverse"))
                return;

            Reverse();
        }
    }
}
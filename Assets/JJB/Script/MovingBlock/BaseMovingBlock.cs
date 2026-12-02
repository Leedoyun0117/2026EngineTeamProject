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
        private Tween _moveTween;

        private void Start()
        {
            _dir = moveDir.normalized;
            Move();
        }

        private void Move()
        {
            _moveTween?.Kill();

            Vector3 target = transform.position + (Vector3)(_dir * 100000f);

            _moveTween = transform.DOMove(target, moveSpeed)
                .SetSpeedBased()
                .SetEase(Ease.Linear);
        }

        private void Reverse()
        {
            _dir *= -1f;
            Move();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Reverse"))
                return;

            Reverse();
        }

        private void OnDisable()
        {
            _moveTween?.Kill();
        }
    }
}
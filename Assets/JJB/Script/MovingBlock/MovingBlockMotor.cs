using System;
using DG.Tweening;
using UnityEngine;

namespace JJB.Script.MovingBlock
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class MovingBlockMotor : MonoBehaviour
    {
        [Header("Move Settings")]
        [SerializeField] private Vector2 moveDirection = Vector2.right;
        [SerializeField] private float moveDistance = 3f;
        [SerializeField] private float moveDuration = 2f;

        [Header("Collision Settings")]
        [SerializeField] private LayerMask blockLayer = ~0;
        [SerializeField] private float skinWidth = 0.02f;

        private Rigidbody2D _rb;
        private Vector2 _dir;
        private Tween _moveTween;
        private bool _isMoving;

        private ContactFilter2D _filter;
        private readonly RaycastHit2D[] _hits = new RaycastHit2D[16];

        public Vector2 Dir => _dir;
        public float MoveSpeed => moveDuration > 0f
            ? moveDistance / moveDuration
            : 0f;

        public event Action<Collider2D> OnObstacleDetected;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();

            _filter = new ContactFilter2D();
            _filter.useTriggers = false;
            _filter.SetLayerMask(blockLayer);
        }

        public void StartMoving()
        {
            if (!CanMove(moveDirection))
                return;

            _isMoving = true;

            if (_moveTween != null && _moveTween.IsActive())
            {
                _moveTween.Play();
                return;
            }

            _dir = moveDirection.normalized;
            Move();
        }
        
        private bool CanMove(Vector2 direction)
        {
            return _rb != null && direction != Vector2.zero && moveDistance > 0f && moveDuration > 0f;
        }

        private void Move()
        {
            if (!_isMoving || !CanMove(_dir))
                return;

            _moveTween?.Kill();

            Vector2 startPos = _rb.position;
            Vector2 currentDir = _dir;

            float progress = 0f;

            _moveTween = DOTween.To(
                    () => progress,
                    value =>
                    {
                        if (!_isMoving || _rb == null)
                            return;

                        progress = value;

                        Vector2 desiredPos = startPos + currentDir * (moveDistance * progress);
                        MoveSafely(desiredPos);
                    },
                    1f,
                    moveDuration
                )
                .SetEase(Ease.Linear)
                .SetUpdate(UpdateType.Fixed)
                .OnComplete(() =>
                {
                    if (!_isMoving || _rb == null)
                        return;

                    Move();
                });
        }

        private void MoveSafely(Vector2 desiredPos)
        {
            if (_rb == null || !_isMoving)
                return;

            Vector2 curPos = _rb.position;
            Vector2 delta = desiredPos - curPos;

            float distance = delta.magnitude;

            if (distance <= 0.0001f)
                return;

            Vector2 dir = delta.normalized;

            int hitCount = _rb.Cast(dir, _filter, _hits, distance + skinWidth);

            float nearestDistance = distance + skinWidth;
            Collider2D nearestCol = null;

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit2D hit = _hits[i];

                if (hit.collider == null || hit.rigidbody == _rb)
                    continue;
                
                float dot = Vector2.Dot(dir, hit.normal);

                if (dot >= -0.01f)
                    continue;

                if (hit.distance < nearestDistance)
                {
                    nearestDistance = hit.distance;
                    nearestCol = hit.collider;
                }
            }

            float allowedDistance = nearestCol != null
                ? Mathf.Clamp(nearestDistance - skinWidth, 0f, distance)
                : distance;

            _rb.MovePosition(curPos + dir * allowedDistance);
            OnObstacleDetected?.Invoke(nearestCol);
        }

        public void ReverseDirection()
        {
            if (!_isMoving)
                return;

            _dir *= -1f;

            _moveTween?.Kill();
            _moveTween = null;

            Move();
        }

        public void StopMoving()
        {
            _isMoving = false;
            _moveTween?.Pause();
            OnObstacleDetected?.Invoke(null);
        }

        private void OnDisable()
        {
            StopMoving();
        }
        
        private void OnDestroy()
        {
            _moveTween?.Kill();
            _moveTween = null;
        }
    }
}
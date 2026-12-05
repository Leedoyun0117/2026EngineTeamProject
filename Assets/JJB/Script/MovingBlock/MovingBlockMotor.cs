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

        private bool _isInitialized;

        private void Awake()
        {
            EnsureInitialized();
        }

        private void EnsureInitialized()
        {
            if (_isInitialized)
                return;

            _rb = GetComponent<Rigidbody2D>();
            _filter = new ContactFilter2D();
            _filter.useTriggers = false;
            _filter.SetLayerMask(blockLayer);
            _isInitialized = true;
        }

        public void StartMoving()
        {
            EnsureInitialized();
            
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
            Collider2D nearestCol = FindNearestObstacle(_rb, dir, distance + skinWidth, null, out float nearestDistance);

            float allowedDistance = distance;
            Collider2D blockedCol = null;

            if (nearestCol != null)
            {
                float gap = Mathf.Max(0f, nearestDistance - skinWidth);
                float remaining = distance - gap;

                if (remaining > 0.0001f)
                {
                    float pushed = TryPush(nearestCol, dir, remaining);
                    allowedDistance = Mathf.Clamp(gap + pushed, 0f, distance);

                    if (pushed < remaining - 0.0001f)
                        blockedCol = nearestCol;
                }
                else
                {
                    allowedDistance = gap;
                }
            }

            _rb.MovePosition(curPos + dir * allowedDistance);
            OnObstacleDetected?.Invoke(blockedCol);
        }
        
        private float TryPush(Collider2D obstacle, Vector2 dir, float pushDistance)
        {
            Rigidbody2D targetRb = obstacle.attachedRigidbody;
            if (targetRb == null || targetRb.bodyType != RigidbodyType2D.Dynamic)
                return 0f;

            Collider2D targetBlock = FindNearestObstacle(targetRb, dir, pushDistance + skinWidth, _rb, out float hitDistance);
            float allowedPush = targetBlock != null
                ? Mathf.Clamp(hitDistance - skinWidth, 0f, pushDistance)
                : pushDistance;

            if (allowedPush > 0.0001f)
                targetRb.MovePosition(targetRb.position + dir * allowedPush);

            return allowedPush;
        }

        private Collider2D FindNearestObstacle(Rigidbody2D caster, Vector2 dir, float castDistance, Rigidbody2D ignoreRb, out float nearestDistance)
        {
            int hitCount = caster.Cast(dir, _filter, _hits, castDistance);
            nearestDistance = castDistance;
            Collider2D nearestCol = null;

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit2D hit = _hits[i];

                if (hit.collider == null || hit.rigidbody == caster || hit.rigidbody == ignoreRb)
                    continue;

                if (Vector2.Dot(dir, hit.normal) >= -0.01f)
                    continue;

                if (hit.distance < nearestDistance)
                {
                    nearestDistance = hit.distance;
                    nearestCol = hit.collider;
                }
            }

            return nearestCol;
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
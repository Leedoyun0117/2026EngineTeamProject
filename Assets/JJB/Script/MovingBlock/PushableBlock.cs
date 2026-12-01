using System.Collections.Generic;
using UnityEngine;

namespace JJB.Script.MovingBlock
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class PushableBlock : MonoBehaviour
    {
        [Header("Push Settings")]
        [SerializeField] private float push = 40f;
        [SerializeField] private float blockDuration = 0.15f;

        [Header("Collision")]
        [SerializeField] private LayerMask obstacleLayer = ~0;
        [SerializeField] private float skinWidth = 0.02f;

        private Rigidbody2D _rb;

        private readonly Dictionary<IPushSource, PushState> _pushers = new();
        private readonly List<IPushSource> _notifyList = new();
        private readonly List<IPushSource> _removeList = new();

        private ContactFilter2D _filter;
        private readonly RaycastHit2D[] _hits = new RaycastHit2D[16];

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();

            _filter = new ContactFilter2D();
            _filter.useTriggers = false;
            _filter.SetLayerMask(obstacleLayer);
        }

        public void ReceivePush(IPushSource source, Vector2 dir, float speed)
        {
            if (source == null || dir.sqrMagnitude < 0.0001f)
                return;

            dir.Normalize();

            if (!_pushers.TryGetValue(source, out PushState state))
            {
                state = new PushState();
                _pushers.Add(source, state);
            }
            else if (Vector2.Dot(state.Direction, dir) < 0.999f)
            {
                state.BlockedTimer = 0f;
                state.Notified = false;
            }

            state.Direction = dir;
            state.Speed = Mathf.Max(0f, speed);
        }

        public void ReleasePush(IPushSource source)
        {
            if (source == null)
                return;

            if (!_pushers.Remove(source, out PushState state))
                return;

            if (_pushers.Count == 0)
            {
                float currentSpeed = Vector2.Dot(_rb.linearVelocity, state.Direction);

                if (currentSpeed > 0f)
                {
                    _rb.linearVelocity -= state.Direction * currentSpeed;
                }
            }
        }

        private void FixedUpdate()
        {
            if (_pushers.Count == 0)
                return;

            _notifyList.Clear();
            _removeList.Clear();

            Vector2 firstDir = Vector2.zero;
            Vector2 totalVelocity = Vector2.zero;

            int count = 0;
            bool hasConflict = false;

            foreach (var pair in _pushers)
            {
                IPushSource source = pair.Key;
                PushState state = pair.Value;

                if (source is Object unityObject && unityObject == null)
                {
                    _removeList.Add(source);
                    continue;
                }

                if (count == 0)
                {
                    firstDir = state.Direction;
                }
                else if (Vector2.Dot(firstDir, state.Direction) < -0.9f)
                {
                    hasConflict = true;
                }

                totalVelocity += state.Direction * state.Speed;
                count++;
            }

            foreach (IPushSource source in _removeList)
                _pushers.Remove(source);

            if (count == 0)
                return;

            if (hasConflict)
            {
                StopAlongDirection(firstDir);
                UpdateBlockedTimers();
                NotifyBlockedSources();
                return;
            }

            Vector2 desiredVelocity = totalVelocity / count;

            if (desiredVelocity.sqrMagnitude < 0.0001f)
                return;

            if (!CanMove(desiredVelocity))
            {
                StopAlongDirection(desiredVelocity.normalized);
                UpdateBlockedTimers();
                NotifyBlockedSources();
                return;
            }

            ResetBlockedTimers();

            ApplyPushVelocity(desiredVelocity);
        }

        private bool CanMove(Vector2 desiredVelocity)
        {
            Vector2 dir = desiredVelocity.normalized;
            float distance = desiredVelocity.magnitude * Time.fixedDeltaTime;
            int hitCount = _rb.Cast(dir, _filter, _hits, distance + skinWidth);

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit2D hit = _hits[i];

                if (hit.collider == null || hit.rigidbody == _rb)
                    continue;

                if (hit.distance < distance + skinWidth)
                    return false;
            }

            return true;
        }

        private void ApplyPushVelocity(Vector2 desiredVelocity)
        {
            Vector2 dir = desiredVelocity.normalized;

            float currentSpeed = Vector2.Dot(_rb.linearVelocity, dir);
            float targetSpeed = desiredVelocity.magnitude;
            float nextSpeed = Mathf.MoveTowards(
                currentSpeed,
                targetSpeed,
                push * Time.fixedDeltaTime
            );

            _rb.linearVelocity += dir * (nextSpeed - currentSpeed);
        }

        private void StopAlongDirection(Vector2 dir)
        {
            float currentSpeed = Vector2.Dot(_rb.linearVelocity, dir);
            _rb.linearVelocity -= dir * currentSpeed;
        }

        private void UpdateBlockedTimers()
        {
            foreach (var pair in _pushers)
            {
                PushState state = pair.Value;

                state.BlockedTimer += Time.fixedDeltaTime;

                if (state.BlockedTimer >= blockDuration && !state.Notified)
                {
                    state.Notified = true;
                    _notifyList.Add(pair.Key);
                }
            }
        }

        private void ResetBlockedTimers()
        {
            foreach (PushState state in _pushers.Values)
            {
                state.BlockedTimer = 0f;
                state.Notified = false;
            }
        }

        private void NotifyBlockedSources()
        {
            foreach (IPushSource source in _notifyList)
            {
                if (source != null)
                    source.OnPushBlocked();
            }

            _notifyList.Clear();
        }

        private void OnDisable()
        {
            _notifyList.Clear();

            foreach (var pair in _pushers)
            {
                if (pair.Key != null)
                    _notifyList.Add(pair.Key);
            }

            _pushers.Clear();

            foreach (IPushSource source in _notifyList)
            {
                if (source != null)
                    source.OnPushBlocked();
            }

            _notifyList.Clear();
        }
    }
}
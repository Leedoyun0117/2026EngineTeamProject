#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using UnityEngine;

namespace LDY.PlayerMotion {
    // 개발용. 물리 스텝마다 몸 y 변화와 접촉 목록을 읽고, 점프가 아닌데 위로 뜬 순간을 기록한다.
    public sealed class ContactProbe {
        public const float LiftThreshold = 0.003f;
        private const int MaxEvents = 8;

        private readonly ContactPoint2D[] _contacts = new ContactPoint2D[16];
        private readonly Collider2D[] _attached = new Collider2D[8];
        private readonly List<string> _lines = new List<string>();
        private readonly List<string> _events = new List<string>();
        private ContactFilter2D _filter = new ContactFilter2D { useTriggers = false };
        private Rigidbody2D _body;
        private float _lastY;
        private bool _wasGrounded;

        public float DeltaY { get; private set; }
        public float BodyY { get; private set; }
        public float RenderY { get; private set; }
        public bool PauseOnLift { get; set; }
        public IReadOnlyList<string> Contacts => _lines;
        public IReadOnlyList<string> Events => _events;

        public void ClearEvents() => _events.Clear();

        public void Sample(IMotionReadout readout) {
            var body = readout?.Body;
            if (body == null || !body.simulated) {
                _body = null;
                return;
            }

            if (body != _body) {
                _body = body;
                _lastY = body.position.y;
                _wasGrounded = readout.IsGrounded;
            }

            BodyY = body.position.y;
            RenderY = body.transform.position.y;
            DeltaY = BodyY - _lastY;
            _lastY = BodyY;
            ReadContacts(body);

            if (_wasGrounded && !readout.IsJumpRising && DeltaY > LiftThreshold)
                Record(readout);

            _wasGrounded = readout.IsGrounded;
        }

        private void Record(IMotionReadout readout) {
            var v = readout.Velocity;
            var entry = $"{Time.time:0.00}s Δy +{DeltaY:0.0000}  v({v.x:0.00},{v.y:0.00})  땅 {(readout.IsGrounded ? "O" : "X")}\n" +
                        (_lines.Count == 0 ? "   접촉 없음" : "   " + string.Join("\n   ", _lines));
            _events.Insert(0, entry);
            if (_events.Count > MaxEvents)
                _events.RemoveAt(_events.Count - 1);
            if (PauseOnLift)
                Debug.Break();
        }

        private void ReadContacts(Rigidbody2D body) {
            _lines.Clear();
            var feet = FeetY(body);
            var count = body.GetContacts(_filter, _contacts);
            for (var i = 0; i < count; i++) {
                var c = _contacts[i];
                var other = c.collider != null && c.collider.attachedRigidbody != body ? c.collider : c.otherCollider;
                if (other == null)
                    continue;

                var otherBody = other.attachedRigidbody;
                var kind = otherBody == null ? "Static" : otherBody.bodyType.ToString();
                _lines.Add($"{other.name} [{LayerMask.LayerToName(other.gameObject.layer)}] {other.GetType().Name} {kind}  " +
                           $"n({c.normal.x:0.00},{c.normal.y:0.00})  발+{c.point.y - feet:0.000}  깊이 {c.separation:0.000}");
            }
        }

        private float FeetY(Rigidbody2D body) {
            var count = body.GetAttachedColliders(_attached);
            var feet = float.PositiveInfinity;
            for (var i = 0; i < count; i++)
                if (_attached[i].enabled && !_attached[i].isTrigger)
                    feet = Mathf.Min(feet, _attached[i].bounds.min.y);
            return float.IsPositiveInfinity(feet) ? body.position.y : feet;
        }
    }
}
#endif

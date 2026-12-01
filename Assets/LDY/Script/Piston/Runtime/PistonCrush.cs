using System.Collections.Generic;
using LDY.Death;
using LDY.Flow;
using UnityEngine;

namespace LDY.Piston {
    // 내려가는 중에 머리 아래 플레이어가 바닥·상자 사이에 끼면 사망 경로(PlayerKill)로 죽인다.
    [DefaultExecutionOrder(10)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PistonMotor))]
    public sealed class PistonCrush : MonoBehaviour {
        private const float CastThickness = 0.02f;
        private const float SupportWidthRatio = 0.8f;

        [SerializeField] private PistonSettings settings;
        [SerializeField] private PlayerMatch player = new PlayerMatch();

        private readonly List<Collider2D> _overlaps = new List<Collider2D>(8);
        private readonly List<Collider2D> _attached = new List<Collider2D>(8);
        private readonly List<RaycastHit2D> _hits = new List<RaycastHit2D>(8);
        private PistonMotor _motor;
        private BoxCollider2D _box;
        private Rigidbody2D _body;
        private ContactFilter2D _filter;

        private void Awake() {
            _motor = GetComponent<PistonMotor>();
            _box = GetComponent<BoxCollider2D>();
            _body = GetComponent<Rigidbody2D>();
            _filter = new ContactFilter2D { useTriggers = false };
        }

        private void FixedUpdate() {
            if (!_motor.IsSlamming) return;

            var tolerance = settings.Crush;
            var bounds = _box.bounds;
            var head = new Span(bounds.min.x, bounds.max.x, _motor.TargetBottom, bounds.max.y);
            var top = bounds.min.y + tolerance.Contact;
            var bottom = _motor.TargetBottom - tolerance.Contact;
            Physics2D.OverlapBox(new Vector2(bounds.center.x, (top + bottom) * 0.5f),
                new Vector2(bounds.size.x, Mathf.Max(CastThickness, top - bottom)), 0f, _filter, _overlaps);

            foreach (var other in _overlaps) {
                if (!player.Matches(other)) continue;
                var target = PlayerSpan(other);
                if (!CrushRule.IsCrushed(true, head, target, SupportTop(target, other.attachedRigidbody), tolerance)) continue;
                PlayerKill.Request(other, DeathCause.Hazard);
                return;
            }
        }

        private Span PlayerSpan(Collider2D hit) {
            var bounds = hit.bounds;
            var body = hit.attachedRigidbody;
            if (body != null) {
                body.GetAttachedColliders(_attached);
                foreach (var c in _attached)
                    if (!c.isTrigger)
                        bounds.Encapsulate(c.bounds);
            }

            return new Span(bounds.min.x, bounds.max.x, bounds.min.y, bounds.max.y);
        }

        private float? SupportTop(Span target, Rigidbody2D playerBody) {
            var origin = new Vector2((target.MinX + target.MaxX) * 0.5f, target.MinY + CastThickness);
            var size = new Vector2((target.MaxX - target.MinX) * SupportWidthRatio, CastThickness);
            Physics2D.BoxCast(origin, size, 0f, Vector2.down, _filter, _hits, settings.SupportProbe + CastThickness);

            float? best = null;
            var bestDistance = float.MaxValue;
            foreach (var hit in _hits) {
                var body = hit.collider.attachedRigidbody;
                if (hit.distance >= bestDistance || body == _body || (playerBody != null && body == playerBody)) continue;
                bestDistance = hit.distance;
                best = hit.centroid.y - CastThickness * 0.5f;
            }

            return best;
        }
    }
}

using System.Collections.Generic;
using LDY.Death;
using LDY.Flow;
using UnityEngine;

namespace LDY.Piston {
    // 찍는 중에 찍는 면 쪽 플레이어가 막는 면 사이에 끼면 사망 경로(PlayerKill)로 죽인다.
    // Down: 머리 아래 ↔ 바닥·상자 윗면. Up: 머리 위 ↔ 천장·상자 아랫면.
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
            var direction = _motor.Direction;
            var sign = PistonAxis.Sign(direction);
            var bounds = _box.bounds;
            var target = _motor.TargetFace;
            var up = direction == PistonDirection.Up;
            var head = up
                ? new Span(bounds.min.x, bounds.max.x, bounds.min.y, target)
                : new Span(bounds.min.x, bounds.max.x, target, bounds.max.y);
            // 지금 찍는 면 조금 안쪽 ~ 이번 스텝 목표 면 조금 바깥
            var from = (up ? bounds.max.y : bounds.min.y) - sign * tolerance.Contact;
            var to = target + sign * tolerance.Contact;
            Physics2D.OverlapBox(new Vector2(bounds.center.x, (from + to) * 0.5f),
                new Vector2(bounds.size.x, Mathf.Max(CastThickness, Mathf.Abs(to - from))), 0f, _filter, _overlaps);

            foreach (var other in _overlaps) {
                if (!player.Matches(other)) continue;
                var span = PlayerSpan(other);
                if (!CrushRule.IsCrushed(true, head, span, Support(span, other.attachedRigidbody, direction), tolerance, direction)) continue;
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

        // 플레이어를 머리 반대편에서 받치는 면. Down: 발밑 바닥·상자의 윗면. Up: 머리 위 천장·상자의 아랫면.
        private float? Support(Span target, Rigidbody2D playerBody, PistonDirection direction) {
            var sign = PistonAxis.Sign(direction);
            var edge = direction == PistonDirection.Up ? target.MaxY : target.MinY;
            var origin = new Vector2((target.MinX + target.MaxX) * 0.5f, edge - sign * CastThickness);
            var size = new Vector2((target.MaxX - target.MinX) * SupportWidthRatio, CastThickness);
            Physics2D.BoxCast(origin, size, 0f, new Vector2(0f, sign), _filter, _hits, settings.SupportProbe + CastThickness);

            float? best = null;
            var bestDistance = float.MaxValue;
            foreach (var hit in _hits) {
                var body = hit.collider.attachedRigidbody;
                if (hit.distance >= bestDistance || body == _body || (playerBody != null && body == playerBody)) continue;
                bestDistance = hit.distance;
                best = hit.centroid.y - sign * CastThickness * 0.5f;
            }

            return best;
        }
    }
}

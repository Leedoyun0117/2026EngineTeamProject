using LDY.PlayerMotion.Core;
using UnityEngine;

namespace LDY.PlayerMotion {
    public readonly struct GroundReport {
        public GroundReport(bool grounded, float supportY, float supportVelocityY) {
            Grounded = grounded;
            SupportY = supportY;
            SupportVelocityY = supportVelocityY;
        }

        public bool Grounded { get; }
        public float SupportY { get; }
        public float SupportVelocityY { get; }
    }

    // 지난 물리 스텝의 접촉점으로 땅을 판정하고, 이동 방향의 낮은 모서리를 미리 찾아 막는다. 트리거는 제외한다.
    public sealed class GroundSensor {
        private const float CastSkin = 0.01f;

        private readonly ContactPoint2D[] _contacts = new ContactPoint2D[16];
        private readonly RaycastHit2D[] _hits = new RaycastHit2D[8];
        private readonly Rigidbody2D _body;
        private readonly Collider2D _shape;
        private int _count;
        private ContactFilter2D _filter;

        public GroundSensor(Rigidbody2D body) {
            _body = body;
            _shape = FindShape(body);
            _filter = new ContactFilter2D { useTriggers = false, useLayerMask = true };
        }

        public GroundReport Last { get; private set; }

        public GroundReport Sense(int layerMask, float minGroundNormalY) {
            _filter.layerMask = layerMask;
            _count = _body.GetContacts(_filter, _contacts);

            var grounded = false;
            var supportY = float.PositiveInfinity;
            var supportVelocityY = 0f;
            for (var i = 0; i < _count; i++) {
                var contact = _contacts[i];
                if (!ContactRules.IsGround(contact.normal.y, minGroundNormalY) || contact.point.y >= supportY)
                    continue;

                grounded = true;
                supportY = contact.point.y;
                var other = contact.rigidbody != _body ? contact.rigidbody : contact.otherRigidbody;
                supportVelocityY = other != null ? other.linearVelocity.y : 0f;
            }

            Last = new GroundReport(grounded, supportY, supportVelocityY);
            return Last;
        }

        // 땅 위에서 디딤면보다 높은 모서리로 파고드는 수평 속도를 줄인다. 반환값이 입력과 같으면 막힌 것 없음.
        public float LimitSide(float velocityX, float dt, float stepTolerance) {
            if (!Last.Grounded || velocityX == 0f)
                return velocityX;

            for (var i = 0; i < _count; i++) {
                var c = _contacts[i];
                if (ContactRules.BlocksSide(c.point.y, Last.SupportY, c.normal.x, c.normal.y, velocityX, stepTolerance))
                    return 0f;
            }

            if (_shape == null || dt <= 0f)
                return velocityX;

            var speed = Mathf.Abs(velocityX);
            var direction = velocityX > 0f ? Vector2.right : Vector2.left;
            var hitCount = _shape.Cast(direction, _filter, _hits, speed * dt + CastSkin);
            for (var i = 0; i < hitCount; i++) {
                var hit = _hits[i];
                if (hit.rigidbody == _body)
                    continue;
                if (!ContactRules.BlocksSide(hit.point.y, Last.SupportY, hit.normal.x, hit.normal.y, velocityX, stepTolerance))
                    continue;

                speed = Mathf.Min(speed, Mathf.Max(0f, hit.distance - CastSkin) / dt);
            }

            return velocityX > 0f ? speed : -speed;
        }

        private static Collider2D FindShape(Rigidbody2D body) {
            var attached = new Collider2D[8];
            var count = body.GetAttachedColliders(attached);
            for (var i = 0; i < count; i++)
                if (attached[i].enabled && !attached[i].isTrigger)
                    return attached[i];
            return null;
        }
    }
}

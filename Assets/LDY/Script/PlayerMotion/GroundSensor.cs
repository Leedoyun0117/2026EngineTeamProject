using System;
using System.Collections.Generic;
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

    // 옆면 가드 한 번의 판정. Reason은 막았을 때 원인 콜라이더, Exempted는 상자라서 무시한 콜라이더.
    public readonly struct SideCheck {
        public SideCheck(float time, float input, float output, string reason, string exempted, Collider2D blocker) {
            Time = time;
            Input = input;
            Output = output;
            Reason = reason;
            Exempted = exempted;
            Blocker = blocker;
        }

        public float Time { get; }
        public float Input { get; }
        public float Output { get; }
        public string Reason { get; }
        public string Exempted { get; }
        public Collider2D Blocker { get; }
        public bool Blocked => Output != Input;
    }

    // 지난 물리 스텝의 접촉점으로 땅을 판정하고, 이동 방향의 낮은 모서리를 미리 찾아 막는다. 트리거는 제외한다.
    public sealed class GroundSensor {
        private const float CastSkin = 0.01f;

        // 진단용: 몸마다 마지막으로 만든 센서.
        private static readonly Dictionary<Rigidbody2D, GroundSensor> ByBody = new Dictionary<Rigidbody2D, GroundSensor>();

        // 관절로 붙은 상대(드래그로 잡은 상자 = Joint2D.connectedBody)는 옆면 가드에서 장애물로 보지 않는다.
        public static bool IgnoreJoinedBodies = true;

        // 가드에서 장애물로 보지 않을 상대 몸 (self, other). 팀원 타입(DragObj)을 아는 쪽이 채운다.
        public static Func<Rigidbody2D, Rigidbody2D, bool> SideExempt;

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
            if (body == null)
                return;
            if (ByBody.Count > 16)
                Prune();
            ByBody[body] = this;
        }

        private static void Prune() {
            var dead = new List<Rigidbody2D>();
            foreach (var key in ByBody.Keys)
                if (key == null)
                    dead.Add(key);
            foreach (var key in dead)
                ByBody.Remove(key);
        }

        public static GroundSensor For(Rigidbody2D body) =>
            body != null && ByBody.TryGetValue(body, out var sensor) ? sensor : null;

        public GroundReport Last { get; private set; }

        // 마지막 LimitSide 결과(진단용). Time은 그때의 Time.fixedTime.
        public SideCheck LastSide { get; private set; }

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
            var result = Limit(velocityX, dt, stepTolerance, out var reason, out var exempted, out var blocker);
            LastSide = new SideCheck(Time.fixedTime, velocityX, result, reason, exempted, blocker);
            return result;
        }

        private float Limit(float velocityX, float dt, float stepTolerance, out string reason, out string exempted,
            out Collider2D blocker) {
            reason = null;
            exempted = null;
            blocker = null;
            if (!Last.Grounded || velocityX == 0f)
                return velocityX;

            for (var i = 0; i < _count; i++) {
                var c = _contacts[i];
                if (!ContactRules.BlocksSide(c.point.y, Last.SupportY, c.normal.x, c.normal.y, velocityX, stepTolerance))
                    continue;

                var other = c.rigidbody != _body ? c.rigidbody : c.otherRigidbody;
                var otherCollider = c.collider != _shape ? c.collider : c.otherCollider;
                if (IsExempt(other)) {
                    exempted = Describe("접촉", otherCollider, c.point, c.normal);
                    continue;
                }

                reason = Describe("접촉", otherCollider, c.point, c.normal);
                blocker = otherCollider;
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
                if (IsExempt(hit.rigidbody)) {
                    exempted = Describe("예측", hit.collider, hit.point, hit.normal);
                    continue;
                }

                var limited = Mathf.Min(speed, Mathf.Max(0f, hit.distance - CastSkin) / dt);
                if (limited < speed) {
                    reason = Describe("예측", hit.collider, hit.point, hit.normal);
                    blocker = hit.collider;
                }
                speed = limited;
            }

            return velocityX > 0f ? speed : -speed;
        }

        private bool IsExempt(Rigidbody2D other) {
            if (other == null || other == _body)
                return false;
            if (IgnoreJoinedBodies && IsJoined(other))
                return true;
            var exempt = SideExempt;
            return exempt != null && exempt(_body, other);
        }

        private bool IsJoined(Rigidbody2D other) {
            foreach (var joint in _body.GetComponents<Joint2D>())
                if (joint.enabled && joint.connectedBody == other)
                    return true;
            return false;
        }

        private string Describe(string kind, Collider2D collider, Vector2 point, Vector2 normal) =>
            $"{kind} {(collider != null ? collider.name : "?")} 점y {point.y:0.000} 디딤y {Last.SupportY:0.000} 법선({normal.x:0.00},{normal.y:0.00})";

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

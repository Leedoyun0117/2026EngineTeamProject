using System.Collections.Generic;
using UnityEngine;

namespace LDY.PlayerMotion {
    // 드래그 관절(FixedJoint2D)로 잡은 상자를 플레이어와 같은 수평 속도로 이동
    // 이동 코드가 매 스텝 플레이어 속도를 대입하면 관절이 질량 1(플레이어) 대 25(상자)로 운동량을 나눠
    // 플레이어만 되끌려 오고 상자는 거의 안 움직임. 그래서 속도가 정해진 "뒤"에 상자(+위에 얹힌 것)에도
    // 같은 수평 속도를 넣어 관절 보정 차이를 없앰. 잡는 동안 상자 바닥 마찰 0, 놓으면 복구
    public sealed class JointCarry {
        public const float AboveNormalY = 0.5f;
        private const int MaxStack = 6;

        private static readonly ContactFilter2D SolidOnly = new ContactFilter2D { useTriggers = false };

        private readonly List<ContactPoint2D> _contacts = new List<ContactPoint2D>();
        private readonly List<Rigidbody2D> _riders = new List<Rigidbody2D>();
        private readonly List<Rigidbody2D> _frontier = new List<Rigidbody2D>();
        private readonly HashSet<Rigidbody2D> _seen = new HashSet<Rigidbody2D>();
        private readonly List<KeyValuePair<Collider2D, PhysicsMaterial2D>> _saved =
            new List<KeyValuePair<Collider2D, PhysicsMaterial2D>>();
        private readonly List<Collider2D> _attached = new List<Collider2D>();
        private PhysicsMaterial2D _slick;
        private Rigidbody2D _slickBox;

        // 쌓인 상자 아래 칸을 끌 때용
        public bool CarryRiders = true;

        // 위 상자 무게로 바닥 마찰이 커져 멈추는 것 방지
        public bool Frictionless = true;

        public IReadOnlyList<Rigidbody2D> Riders => _riders;
        public Rigidbody2D Box { get; private set; }

        // 이동 코드가 속도를 정한 뒤, 물리 스텝 전에 호출해야 함
        public void Apply(Rigidbody2D player, Rigidbody2D box) {
            if (player == null || box == null || box.bodyType != RigidbodyType2D.Dynamic) {
                Release();
                return;
            }

            if (Box != box)
                Release();
            Box = box;

            if (Frictionless)
                Slick(box);
            else
                Restore();

            var vx = player.linearVelocity.x;
            box.linearVelocityX = vx;

            _riders.Clear();
            if (CarryRiders)
                CollectRiders(box, player, _riders);
            foreach (var rider in _riders)
                rider.linearVelocityX = vx;
        }

        // 마찰 복구 + 같이 옮기던 위 상자 수평 속도 정지(태영 코드가 잡은 상자 멈추는 것과 맞춤)
        public void Release() {
            Restore();
            foreach (var rider in _riders)
                if (rider != null && rider.bodyType == RigidbodyType2D.Dynamic)
                    rider.linearVelocityX = 0f;
            _riders.Clear();
            Box = null;
        }

        // exclude(플레이어) 제외
        public void CollectRiders(Rigidbody2D box, Rigidbody2D exclude, List<Rigidbody2D> results) {
            results.Clear();
            _seen.Clear();
            _seen.Add(box);
            if (exclude != null)
                _seen.Add(exclude);
            _frontier.Clear();
            _frontier.Add(box);

            for (var depth = 0; depth < MaxStack && _frontier.Count > 0; depth++) {
                var next = new List<Rigidbody2D>();
                foreach (var below in _frontier) {
                    _contacts.Clear();
                    below.GetContacts(SolidOnly, _contacts);
                    foreach (var c in _contacts) {
                        var other = Other(c, below);
                        if (other == null || c.normal.y > -AboveNormalY || other.bodyType != RigidbodyType2D.Dynamic)
                            continue;
                        if (!_seen.Add(other))
                            continue;
                        results.Add(other);
                        next.Add(other);
                    }
                }

                _frontier.Clear();
                _frontier.AddRange(next);
            }
        }

        // normal은 상대 → self 방향(위에 얹힌 것이면 아래 방향)
        public static Rigidbody2D Other(ContactPoint2D c, Rigidbody2D self) =>
            c.rigidbody != self ? c.rigidbody : c.otherRigidbody;

        public static Collider2D OtherCollider(ContactPoint2D c, Rigidbody2D self) =>
            c.rigidbody != self ? c.collider : c.otherCollider;

        private void Slick(Rigidbody2D box) {
            if (_slickBox == box)
                return;
            Restore();

            _slick ??= new PhysicsMaterial2D("LDY_DragSlick") {
                friction = 0f,
                bounciness = 0f,
                frictionCombine = PhysicsMaterialCombine2D.Minimum,
                bounceCombine = PhysicsMaterialCombine2D.Minimum
            };
            _attached.Clear();
            box.GetAttachedColliders(_attached);
            foreach (var collider in _attached) {
                if (collider == null || collider.isTrigger)
                    continue;
                _saved.Add(new KeyValuePair<Collider2D, PhysicsMaterial2D>(collider, collider.sharedMaterial));
                collider.sharedMaterial = _slick;
            }

            _slickBox = box;
        }

        private void Restore() {
            foreach (var pair in _saved)
                if (pair.Key != null)
                    pair.Key.sharedMaterial = pair.Value;
            _saved.Clear();
            _slickBox = null;
        }
    }
}

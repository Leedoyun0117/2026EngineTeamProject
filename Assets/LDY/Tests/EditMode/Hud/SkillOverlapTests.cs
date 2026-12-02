using System.Collections.Generic;
using LDY.Hud.Physics;
using NUnit.Framework;
using UnityEngine;

namespace LDY.Tests {
    // 사거리는 중심 거리가 아니라 콜라이더 겹침(태영 스킬의 Physics2D.OverlapCircleAll과 같은 질의).
    // 상자 콜라이더 경계와 원 사이 간격으로 경계값을 본다. 간격 0.05는 Box2D 다각형 여유(약 0.01)보다 충분히 크다.
    public class SkillOverlapTests {
        private readonly List<GameObject> _made = new List<GameObject>();
        private readonly SkillOverlap _overlap = new SkillOverlap();

        [TearDown]
        public void Clear() {
            foreach (var go in _made)
                if (go != null)
                    Object.DestroyImmediate(go);
            _made.Clear();
        }

        private GameObject Box(float minX, float minY, float size = 1f, bool trigger = false, int layer = 0) {
            var go = new GameObject("OverlapBox") { layer = layer };
            go.transform.position = new Vector3(minX + size * 0.5f, minY + size * 0.5f, 0f);
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(size, size);
            box.isTrigger = trigger;
            _made.Add(go);
            Physics2D.SyncTransforms();
            return go;
        }

        private bool InRange(GameObject target, float cx, float cy, float radius) {
            _overlap.Query(new Vector2(cx, cy), radius);
            return _overlap.Contains(target);
        }

        [Test]
        public void InsideIsInRange() => Assert.IsTrue(InRange(Box(-0.25f, -0.25f, 0.5f), 0f, 0f, 1f));

        [Test]
        public void EdgeExactlyTouchingIsInRange() => Assert.IsTrue(InRange(Box(1f, -0.5f), 0f, 0f, 1f));

        [Test]
        public void EdgeSlightlyOutsideIsOutOfRange() => Assert.IsFalse(InRange(Box(1.05f, -0.5f), 0f, 0f, 1f));

        [Test]
        public void ObjectCenterFarButCornerInsideIsInRange() {
            var box = Box(0.65f, 0.65f);
            var center = (Vector2)box.transform.position;
            Assert.Greater(center.magnitude, 1f, "중심 거리로는 사거리 밖");
            Assert.IsTrue(InRange(box, 0f, 0f, 1f), "모서리만 원 안에 걸려도 스킬은 잡는다");
        }

        [Test]
        public void CornerJustOutsideIsOutOfRange() => Assert.IsFalse(InRange(Box(0.75f, 0.75f), 0f, 0f, 1f));

        // 예전 테스트의 점(1.5,1.5)을 모서리로 둔 상자. 간격 0.007은 Box2D 여유 안쪽이라 값은 단정하지 않고 스킬 질의와 같은지만 본다.
        [Test]
        public void PreviouslyFailingCaseUsesColliderNotCenter() {
            var borderline = Box(1.5f, 1.5f);
            Assert.AreEqual(Reference(borderline, 1f, 1f, 0.7f), InRange(borderline, 1f, 1f, 0.7f));
            Assert.IsTrue(InRange(Box(1.45f, 1.45f), 1f, 1f, 0.7f), "가장 가까운 모서리까지 0.636");
            Assert.IsFalse(InRange(Box(1.55f, 1.55f), 1f, 1f, 0.7f), "가장 가까운 모서리까지 0.778");
        }

        private static bool Reference(GameObject target, float cx, float cy, float radius) {
            foreach (var hit in Physics2D.OverlapCircleAll(new Vector2(cx, cy), radius))
                if (hit.gameObject == target)
                    return true;
            return false;
        }

        [Test]
        public void MatchesOverlapCircleAllForTriggersAndIgnoreRaycast() {
            var solid = Box(-0.2f, -0.2f, 0.4f);
            var trigger = Box(0.2f, 0.2f, 0.4f, true);
            var ignored = Box(-0.6f, -0.6f, 0.4f, false, 2);
            _overlap.Query(Vector2.zero, 1f);
            var reference = new HashSet<GameObject>();
            foreach (var hit in Physics2D.OverlapCircleAll(Vector2.zero, 1f))
                reference.Add(hit.gameObject);

            foreach (var go in new[] { solid, trigger, ignored })
                Assert.AreEqual(reference.Contains(go), _overlap.Contains(go), go.name + " layer " + go.layer);
            Assert.IsFalse(_overlap.Contains(ignored), "Ignore Raycast 레이어는 기본 질의에서 빠진다");
        }
    }
}

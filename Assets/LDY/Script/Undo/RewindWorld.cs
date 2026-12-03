using System;
using System.Collections.Generic;
using LDY.PlayerMotion;
using LDY.Rewind;
using Unity.Cinemachine;
using UnityEngine;

namespace LDY.Script {
    // 위치 복귀가 월드에서 하는 일: 안전 위치 조건 읽기, 도착 지점 검사, 실제 이동.
    // 팀원 코드는 읽기만 한다(플레이어 몸은 LDY MotionReadouts로 얻고, 줄·상자 해제는 LDY 쪽 코드와 공개 관절만 만진다).
    internal static class RewindWorld {
        private static readonly List<Collider2D> Own = new List<Collider2D>(8);
        private static readonly List<Collider2D> Overlaps = new List<Collider2D>(16);
        private static readonly List<RaycastHit2D> Hits = new List<RaycastHit2D>(8);

        // 플레이어 몸의 단단한 콜라이더를 합친 상자. 없으면 false.
        public static bool TryBounds(Rigidbody2D body, out Bounds bounds) {
            bounds = default;
            var found = false;
            body.GetAttachedColliders(Own);
            foreach (var c in Own) {
                if (c == null || !c.enabled || c.isTrigger) continue;
                if (!found) {
                    bounds = c.bounds;
                    found = true;
                }
                else {
                    bounds.Encapsulate(c.bounds);
                }
            }

            return found;
        }

        public static SpotFacts Read(IMotionReadout readout, RewindTuning t, bool alt, bool dying, bool locked, bool frozen) {
            var body = readout.Body;
            var overlapping = false;
            var moving = false;
            var dynamicGround = false;
            var hazard = false;

            if (TryBounds(body, out var bounds)) {
                overlapping = HasSolidOverlap(body, bounds.center, ShrinkSize(bounds, t));
                hazard = HasHazardNear(body, bounds, t);
                ProbeGround(body, t, out moving, out dynamicGround);
            }

            return new SpotFacts(readout.IsGrounded, overlapping, moving, dynamicGround, hazard, alt, dying, locked, frozen, false);
        }

        // 도착 지점에서 플레이어 상자가 다른 단단한 콜라이더와 겹치는가.
        public static bool IsDestinationFree(Rigidbody2D body, SafeSpot spot, RewindTuning t) {
            if (!TryBounds(body, out var bounds)) return true;
            var delta = new Vector2(spot.X, spot.Y) - body.position;
            return !HasSolidOverlap(body, (Vector2)bounds.center + delta, ShrinkSize(bounds, t));
        }

        public static void Warp(Rigidbody2D body, SafeSpot spot) {
            var destination = new Vector2(spot.X, spot.Y);
            var delta = destination - body.position;

            ReleaseRopes();
            ReleaseBox();

            var transform = body.transform;
            transform.position = new Vector3(destination.x, destination.y, transform.position.z);
            body.position = destination;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            Physics2D.SyncTransforms();

            NotifyCameras(transform, delta);
        }

        // 매달린 줄을 놓는다. 컴포넌트를 껐다 켜면 OnDisable이 매달려 있을 때만 강제 해제하고 입력을 다시 연다(LDY 코드).
        private static void ReleaseRopes() {
            foreach (var rope in UnityEngine.Object.FindObjectsByType<RopeHangController>(FindObjectsSortMode.None)) {
                if (!rope.isActiveAndEnabled) continue;
                rope.enabled = false;
                rope.enabled = true;
            }
        }

        // 잡고 있던 상자를 놓는다. 관절만 끊는다(상자 질량은 태영 코드가 C를 놓을 때 되돌린다).
        private static void ReleaseBox() {
            var joint = DragAssist.Joint;
            if (joint != null && joint.enabled) {
                var box = joint.connectedBody;
                joint.connectedBody = null;
                joint.enabled = false;
                if (box != null) box.linearVelocity = Vector2.zero;
            }

            DragAssist.Carry.Release();
        }

        // Cinemachine에 "타겟이 순간이동했다"를 알려 카메라가 튀거나 한참 따라가지 않게 한다.
        private static void NotifyCameras(Transform player, Vector2 delta) {
            foreach (var cam in UnityEngine.Object.FindObjectsByType<CinemachineCamera>(FindObjectsSortMode.None)) {
                var follow = cam.Follow;
                if (follow == null || !(follow == player || follow.IsChildOf(player))) continue;
                cam.OnTargetObjectWarped(follow, new Vector3(delta.x, delta.y, 0f));
            }
        }

        private static Vector2 ShrinkSize(Bounds b, RewindTuning t) =>
            new Vector2(Mathf.Max(0.05f, b.size.x - t.OverlapShrink), Mathf.Max(0.05f, b.size.y - t.OverlapShrink));

        private static ContactFilter2D Filter(Rigidbody2D body, bool triggers) {
            var filter = new ContactFilter2D { useTriggers = triggers };
            filter.SetLayerMask(Physics2D.GetLayerCollisionMask(body.gameObject.layer));
            return filter;
        }

        private static bool IsSelf(Collider2D c, Rigidbody2D body) {
            if (c.attachedRigidbody == body || c.transform.IsChildOf(body.transform)) return true;
            var joint = DragAssist.Joint;
            return joint != null && joint.enabled && joint.connectedBody != null && c.attachedRigidbody == joint.connectedBody;
        }

        private static bool HasSolidOverlap(Rigidbody2D body, Vector2 center, Vector2 size) {
            Physics2D.OverlapBox(center, size, 0f, Filter(body, false), Overlaps);
            foreach (var c in Overlaps)
                if (c != null && !c.isTrigger && !IsSelf(c, body)) return true;
            return false;
        }

        private static bool HasHazardNear(Rigidbody2D body, Bounds bounds, RewindTuning t) {
            var size = new Vector2(bounds.size.x + t.HazardMargin, bounds.size.y + t.HazardMargin);
            var filter = new ContactFilter2D { useTriggers = true };
            Physics2D.OverlapBox(bounds.center, size, 0f, filter, Overlaps);
            foreach (var c in Overlaps) {
                if (c == null || IsSelf(c, body)) continue;
                if (Array.IndexOf(t.HazardLayers, LayerMask.LayerToName(c.gameObject.layer)) >= 0) return true;
                foreach (var m in c.GetComponentsInParent<MonoBehaviour>())
                    if (m != null && Array.IndexOf(t.HazardTypeNames, m.GetType().Name) >= 0) return true;
            }

            return false;
        }

        private static void ProbeGround(Rigidbody2D body, RewindTuning t, out bool moving, out bool dynamicGround) {
            moving = false;
            dynamicGround = false;

            // 발판에 자식으로 붙어 있으면(PlayerBlockFollow) 움직이는 발판 위다.
            var parent = body.transform.parent;
            if (parent != null && HasTag(parent.gameObject, t.MovingTags)) moving = true;

            body.Cast(Vector2.down, Filter(body, false), Hits, t.GroundProbe);
            RaycastHit2D? ground = null;
            foreach (var hit in Hits) {
                if (hit.collider == null || hit.normal.y <= 0.5f || IsSelf(hit.collider, body)) continue;
                if (ground == null || hit.distance < ground.Value.distance) ground = hit;
            }

            if (ground == null) return;

            var other = ground.Value.rigidbody;
            var owner = other != null ? other.gameObject : ground.Value.collider.gameObject;
            if (HasTag(owner, t.MovingTags) || HasTag(ground.Value.collider.gameObject, t.MovingTags)) moving = true;
            if (other != null && other.bodyType == RigidbodyType2D.Kinematic) moving = true;
            if (other != null && other.bodyType == RigidbodyType2D.Dynamic) dynamicGround = true;
        }

        private static bool HasTag(GameObject go, string[] tags) {
            foreach (var tag in tags)
                if (go.CompareTag(tag)) return true;
            return false;
        }
    }
}

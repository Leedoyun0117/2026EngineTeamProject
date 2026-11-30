using System.Collections.Generic;
using LDY.Flow;
using UnityEngine;

namespace LDY.Piston {
    // 머리 아랫변에서 아래로 BoxCast해 가장 가까운 바닥(레이어) 또는 IPistonStopper의 윗면을 찾는다. 플레이어는 멈춤 대상이 아니다.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PistonStopSensor : MonoBehaviour {
        private const float Skin = 0.02f;
        private const float Thickness = 0.02f;
        private const float WidthRatio = 0.9f;

        [SerializeField] private PistonSettings settings;
        [SerializeField] private PlayerMatch player = new PlayerMatch();

        private readonly List<RaycastHit2D> _hits = new List<RaycastHit2D>(16);
        private Rigidbody2D _body;
        private ContactFilter2D _filter;

        private void Awake() {
            _body = GetComponent<Rigidbody2D>();
            _filter = new ContactFilter2D { useTriggers = false };
        }

        public StopSurface? Find(Bounds head, float distance, bool floorOnly) {
            var origin = new Vector2(head.center.x, head.min.y + Skin);
            var size = new Vector2(head.size.x * WidthRatio, Thickness);
            Physics2D.BoxCast(origin, size, 0f, Vector2.down, _filter, _hits, distance + Skin);

            StopSurface? best = null;
            var bestDistance = float.MaxValue;
            foreach (var hit in _hits) {
                if (hit.distance >= bestDistance || !Classify(hit.collider, floorOnly, out var kind)) continue;
                bestDistance = hit.distance;
                best = new StopSurface(hit.centroid.y - Thickness * 0.5f, kind);
            }

            return best;
        }

        private bool Classify(Collider2D other, bool floorOnly, out StopKind kind) {
            kind = StopKind.Floor;
            if (other.attachedRigidbody == _body || player.Matches(other)) return false;
            if (other.GetComponentInParent<IPistonStopper>() != null) {
                kind = StopKind.Stopper;
                return !floorOnly;
            }

            return (settings.FloorLayers.value & (1 << other.gameObject.layer)) != 0;
        }
    }
}

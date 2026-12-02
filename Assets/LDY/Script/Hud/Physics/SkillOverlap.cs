using System.Collections.Generic;
using UnityEngine;

namespace LDY.Hud.Physics {
    // 태영 스킬의 사거리 판정과 같은 질의. TargetSelector_HTY.DetectTargets와 DragSkill_HTY.UseSkill은
    // Physics2D.OverlapCircleAll(transform.position, _detectRange)를 기본 인자로 부른다:
    // 콜라이더 모양이 원과 겹치면 사거리 안(중심 거리 아님), 레이어는 DefaultRaycastLayers, 트리거는 queriesHitTriggers.
    // 대상은 겹친 콜라이더와 같은 GameObject(TryGetComponent)라서 GameObject 단위로 기록한다.
    public sealed class SkillOverlap {
        private readonly List<Collider2D> _hits = new List<Collider2D>();
        private readonly HashSet<GameObject> _inRange = new HashSet<GameObject>();

        public static ContactFilter2D Filter() => new ContactFilter2D {
            useLayerMask = true,
            layerMask = Physics2D.DefaultRaycastLayers,
            useTriggers = Physics2D.queriesHitTriggers
        };

        public void Query(Vector2 center, float radius) {
            _hits.Clear();
            _inRange.Clear();
            Physics2D.OverlapCircle(center, radius, Filter(), _hits);
            foreach (var hit in _hits)
                if (hit != null)
                    _inRange.Add(hit.gameObject);
        }

        public bool Contains(GameObject target) => target != null && _inRange.Contains(target);
    }
}

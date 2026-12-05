using System.Collections.Generic;
using JJB.Script.Player;
using LDY.Hud.Core;
using UnityEngine;

namespace LDY.Hud {
    public readonly struct CueTarget {
        public CueTarget(Component owner, Collider2D collider, SpriteRenderer sprite, AbilityId ability,
            IReadOnlyList<SpriteRenderer> parts = null) {
            Owner = owner;
            Collider = collider;
            Sprite = sprite;
            Ability = ability;
            Parts = parts;
        }

        public Component Owner { get; }
        public Collider2D Collider { get; }
        public SpriteRenderer Sprite { get; }
        public AbilityId Ability { get; }
        // 대상 자신의 그림이 투명(알파 0)이라 바깥선을 대신 받을 자식 그림들. null이면 Sprite 하나에 바깥선을 단다.
        public IReadOnlyList<SpriteRenderer> Parts { get; }
        public bool Alive => Owner != null && Collider != null;
    }

    // 카메라에 보이는 영역 안에서 든 능력의 대상만 모은다. 태영 스킬처럼 겹친 콜라이더와 같은 GameObject의 컴포넌트만 본다
    // (TargetSelector_HTY: col.TryGetComponent(Object_HTY), DragSkill_HTY: coll.TryGetComponent(DragObj)).
    public sealed class CueTargetScanner {
        private const int BufferSize = 128;

        private readonly Collider2D[] _hits = new Collider2D[BufferSize];
        private readonly HashSet<GameObject> _seen = new HashSet<GameObject>();
        private ContactFilter2D _filter = new ContactFilter2D { useTriggers = true };

        public void Scan(Camera camera, AbilityId held, List<CueTarget> results) {
            results.Clear();
            _seen.Clear();
            if (camera == null || !camera.orthographic)
                return;

            var view = ViewRect(camera);
            var count = Physics2D.OverlapArea(view.min, view.max, _filter, _hits);
            for (var i = 0; i < count; i++) {
                var hit = _hits[i];
                if (hit == null || !_seen.Add(hit.gameObject) || hit.GetComponentInParent<JJBPlayer>() != null)
                    continue;

                var hasDragObj = hit.TryGetComponent<DragObj>(out var dragObj);
                var hasObject = hit.TryGetComponent<Object_HTY>(out var objectHty);
                var canIf = hasObject ? CanIfMap.Resolve(objectHty._myCan.ToString()) : AbilityId.None;
                if (!CueTargetRule.Matches(held, hasDragObj, canIf))
                    continue;

                Component owner = held == AbilityId.Drag ? dragObj : objectHty;
                var sprite = hit.GetComponent<SpriteRenderer>();
                if (sprite == null)
                    sprite = hit.GetComponentInChildren<SpriteRenderer>();
                results.Add(new CueTarget(owner, hit, sprite, held, OutlineParts(hit.gameObject, sprite)));
            }
        }

        // 자신의 SpriteRenderer가 투명한 묶음(StopBlack 벽 덩어리 등)이면 자식 블록들을 돌려준다. 우리 표시용(DontSave) 렌더러는 뺀다.
        private static IReadOnlyList<SpriteRenderer> OutlineParts(GameObject owner, SpriteRenderer sprite) {
            if (sprite == null || sprite.gameObject != owner || sprite.color.a >= SpriteOutline.HiddenAlpha)
                return null;

            var parts = new List<SpriteRenderer>();
            foreach (var child in owner.GetComponentsInChildren<SpriteRenderer>(true))
                if (child.gameObject != owner && (child.hideFlags & HideFlags.DontSave) == 0)
                    parts.Add(child);
            return parts;
        }

        public static Rect ViewRect(Camera camera) {
            var height = camera.orthographicSize * 2f;
            var width = height * camera.aspect;
            var center = camera.transform.position;
            return new Rect(center.x - width * 0.5f, center.y - height * 0.5f, width, height);
        }
    }
}

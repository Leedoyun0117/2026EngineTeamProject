using HTY._01.Scripts.Skill;
using LDY.Hud.Adapters;
using LDY.Hud.Core;
using LDY.Hud.Physics;
using UnityEngine;

namespace LDY.Hud {
    // 능력별 사거리. 드래그는 DragSkill_HTY, 나머지는 TargetSelector_HTY와 같은 원(그 컴포넌트의 transform.position, _detectRange)으로
    // SkillOverlap 질의를 한다. 태영 코드에 공개 값이 없어 비공개 필드를 읽고, 못 읽으면 항상 사거리 안으로 본다.
    public sealed class SkillRangeReader {
        private const float RetrySeconds = 1f;

        private static readonly PrivateField<float> SelectorRange =
            PrivateField<float>.Find(typeof(TargetSelector_HTY), "_detectRange");
        private static readonly PrivateField<float> DragRange =
            PrivateField<float>.Find(typeof(DragSkill_HTY), "_detectRange");

        private readonly SkillOverlap _overlap = new SkillOverlap();
        private TargetSelector_HTY _selector;
        private DragSkill_HTY _drag;
        private float _nextTry;
        private bool _known;

        public TargetSelector_HTY Selector {
            get {
                Find();
                return _selector;
            }
        }

        // 프레임마다 한 번, 대상들을 묻기 전에 부른다.
        public void Prepare(AbilityId ability) {
            Find();
            _known = TryCircle(ability, out var center, out var radius);
            if (_known)
                _overlap.Query(center, radius);
        }

        public bool InRange(GameObject target) => !_known || _overlap.Contains(target);

        private bool TryCircle(AbilityId ability, out Vector2 center, out float radius) {
            center = default;
            radius = 0f;
            if (ability == AbilityId.Drag) {
                if (_drag == null || DragRange == null)
                    return false;
                center = _drag.transform.position;
                radius = DragRange.Read(_drag);
                return true;
            }

            if (_selector == null || SelectorRange == null)
                return false;
            center = _selector.transform.position;
            radius = SelectorRange.Read(_selector);
            return true;
        }

        private void Find() {
            if (_selector != null && _drag != null || Time.unscaledTime < _nextTry)
                return;

            _nextTry = Time.unscaledTime + RetrySeconds;
            var manager = SkillManager_HTY.Instance;
            if (_selector == null)
                _selector = manager != null ? manager.GetComponentInParent<TargetSelector_HTY>() : null;
            if (_selector == null)
                _selector = Object.FindFirstObjectByType<TargetSelector_HTY>();
            if (_drag == null && manager != null)
                _drag = manager.GetComponentInChildren<DragSkill_HTY>(true);
        }
    }
}

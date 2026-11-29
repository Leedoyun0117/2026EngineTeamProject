using JJB.Script.Player.Interface;
using LDY.Hud.Adapters;
using LDY.Hud.Core;
using UnityEngine;

namespace LDY.Hud {
    // 대상(부모) 하나의 능력·흡수 여부를 한 번 읽고, 든 능력이 바뀔 때(이벤트)와 R 선택 중에만 AffordanceView를 갱신한다.
    [RequireComponent(typeof(AffordanceView))]
    public sealed class AffordanceDriver : MonoBehaviour {
        [SerializeField] private AffordanceView view;

        private Transform _target;
        private AbilityId _objectAbility;
        private bool _absorbable;
        private AbilitySlotState _held;
        private bool _selected;
        private bool _subscribed;

        private void Reset() => view = GetComponent<AffordanceView>();

        private void OnEnable() {
            if (view == null)
                view = GetComponent<AffordanceView>();

            ReadTarget();
            HeldAbilityFeed.Acquire();
            HeldAbilityFeed.Changed += OnHeldChanged;
            _subscribed = true;
            _held = HeldAbilityFeed.Current;
            _selected = false;
            Refresh();
        }

        private void OnDisable() {
            if (!_subscribed)
                return;

            HeldAbilityFeed.Changed -= OnHeldChanged;
            HeldAbilityFeed.Release();
            _subscribed = false;
        }

        // 든 능력이 없는 동안은 SkillManager를 느리게 다시 찾고, 능력이 있는 동안에만 선택 대상을 본다.
        private void Update() {
            HeldAbilityFeed.Poll();
            if (!_held.HasAbility) {
                if (_selected) {
                    _selected = false;
                    Refresh();
                }

                return;
            }

            var selected = _target != null && SelectedTargetFeed.Current == _target;
            if (selected == _selected)
                return;

            _selected = selected;
            Refresh();
        }

        private void OnHeldChanged(AbilitySlotState slot) {
            _held = slot;
            Refresh();
        }

        private void ReadTarget() {
            var objectHty = GetComponentInParent<Object_HTY>();
            var absorbable = GetComponentInParent<IAbsorbable>() as Component;
            _target = objectHty != null ? objectHty.transform : absorbable != null ? absorbable.transform : transform.parent;
            _objectAbility = objectHty != null ? CanIfMap.Resolve(objectHty._myCan.ToString()) : AbilityId.None;
            _absorbable = absorbable != null;
            view.Bind(_target);
        }

        private void Refresh() =>
            view.Show(AffordanceResolver.Resolve(new AffordanceInput(_objectAbility, _absorbable, _held, _selected)));
    }
}

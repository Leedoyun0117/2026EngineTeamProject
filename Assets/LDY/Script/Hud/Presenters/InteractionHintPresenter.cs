using System.Collections.Generic;
using LDY.Hud.Adapters;
using LDY.Hud.Core;
using LDY.PlayerLocate;
using UnityEngine;

namespace LDY.Hud {
    // 플레이어 가까이의 대상 하나(또는 R로 고른 대상)에 능력·흡수 힌트를 띄운다. HUD 프리팹과 따로 씬에 놓는다.
    // 대상 목록은 주기적인 OverlapCircle로 만든다(프레임마다 오브젝트 전체 검색을 하지 않는다).
    public sealed class InteractionHintPresenter : MonoBehaviour {
        [SerializeField] private InteractionHintView view;
        [SerializeField] [Min(0.5f)] private float nearDistance = 2.5f;
        [SerializeField] [Min(0.05f)] private float scanInterval = 0.15f;
        [SerializeField] [Min(0.2f)] private float lookupInterval = 0.5f;
        [SerializeField] private LayerMask targetLayers = ~0;
        [SerializeField] private bool showAbsorb = true;

        private readonly List<HintTargetInfo> _found = new List<HintTargetInfo>();
        private readonly List<HintCandidate> _candidates = new List<HintCandidate>();
        private readonly List<AbilityId> _usable = new List<AbilityId>(1);
        private HintTargetScanner _scanner;
        private HtySkillAbilitySource _ability;
        private TargetSelector_HTY _selector;
        private GameObject _player;
        private float _scanTimer;
        private float _lookupTimer;
        private HintTargetInfo _shown;
        private bool _hasShown;

        private void Awake() {
            _scanner = new HintTargetScanner(targetLayers);
            _ability = new HtySkillAbilitySource();
            if (view != null)
                view.Hide();
        }

        private void OnDestroy() => _ability?.Dispose();

        private void LateUpdate() {
            var deltaTime = Time.unscaledDeltaTime;
            Lookup(deltaTime);
            if (view == null || _player == null) {
                Hide();
                return;
            }

            _ability.Refresh();
            _scanTimer -= deltaTime;
            if (_scanTimer <= 0f) {
                _scanTimer = scanInterval;
                Rescan();
            }

            Present();
        }

        private void Lookup(float deltaTime) {
            if (_player != null && _selector != null)
                return;

            _lookupTimer -= deltaTime;
            if (_lookupTimer > 0f)
                return;

            _lookupTimer = lookupInterval;
            if (_player == null)
                _player = PrimaryPlayerLocator.Find(this);
            if (_selector == null)
                _selector = FindFirstObjectByType<TargetSelector_HTY>();
        }

        private void Rescan() {
            _scanner.Scan(_player.transform.position, nearDistance, _found);
            var selected = SelectedTarget();
            if (selected.Target != null && !Contains(selected.Target))
                _found.Add(selected);

            _candidates.Clear();
            var origin = (Vector2)_player.transform.position;
            foreach (var info in _found)
                _candidates.Add(new HintCandidate(info.Target.GetInstanceID(),
                    ((Vector2)info.Target.position - origin).sqrMagnitude));

            var selectedId = selected.Target != null ? selected.Target.GetInstanceID() : HintTargetPicker.NoSelection;
            var index = HintTargetPicker.Pick(_candidates, selectedId, nearDistance);
            _hasShown = index >= 0;
            _shown = _hasShown ? _found[index] : default;
        }

        // R로 대상을 고르는 중: 능력을 들고 있고 선택기가 대상을 쥐고 있을 때.
        private HintTargetInfo SelectedTarget() {
            if (_selector == null || !_ability.Slot.HasAbility || _selector._currentTarget == null)
                return default;

            return HintTargetReader.TryRead(_selector._currentTarget, out var info) ? info : default;
        }

        private bool Contains(Transform target) {
            foreach (var info in _found)
                if (info.Target == target)
                    return true;
            return false;
        }

        private void Present() {
            if (!_hasShown || _shown.Target == null) {
                Hide();
                return;
            }

            _usable.Clear();
            _usable.Add(_shown.Ability);
            var display = InteractionHintResolver.Resolve(_usable, _shown.Absorbable, _ability.Slot, showAbsorb);
            view.Show(display, WorldBounds.Of(_shown.Target.gameObject));
        }

        private void Hide() {
            _hasShown = false;
            if (view != null)
                view.Hide();
        }
    }
}

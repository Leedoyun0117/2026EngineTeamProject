using System;
using HTY._01.Scripts.Skill;
using JJB.Script.Player;
using LDY.Audio;
using LDY.Audio.Core;
using LDY.Hud.Core;
using UnityEngine;

namespace LDY.Hud.Adapters {
    // 흡수 성공 이벤트. 태영 SkillChanged(새 능력)와, 흡수 키를 누른 뒤 흡수 대상이 사라졌는데 능력이 그대로인 경우(중복)를 알린다.
    // 출발점은 흡수 키를 누를 때 지빈 흡수 원 안에 있던 대상의 중심.
    internal sealed class AbilityAcquireSource : IAcquireSource, IHudRefreshable, IDisposable {
        private const float PressWindowSeconds = 0.5f;

        private readonly HtySkillAbilitySource _ability;
        private readonly JjbAbsorbTargetSource _absorb;
        private SkillManager_HTY _manager;
        private bool _changed;
        private bool _hasCandidate;
        private GameObject _candidate;
        private AbilityId _candidateAbility;
        private Vector2 _candidateCenter;
        private float _pressedAt;

        public AbilityAcquireSource(HtySkillAbilitySource ability, JjbAbsorbTargetSource absorb) {
            _ability = ability;
            _absorb = absorb;
            if (_absorb != null)
                _absorb.AbsorbPressed += OnPressed;
        }

        public event Action<AcquireEvent> Acquired;

        public void Refresh() {
            Track();
            if (_changed) {
                _changed = false;
                Raise(AcquireJudge.Judge(true, _ability.Slot, false, AbilityId.None));
                Forget();
                return;
            }

            if (!_hasCandidate)
                return;

            if (_candidate == null) {
                Raise(AcquireJudge.Judge(false, _ability.Slot, true, _candidateAbility));
                Forget();
            }
            else if (Time.unscaledTime - _pressedAt > PressWindowSeconds) {
                Forget();
            }
        }

        public void Dispose() {
            if (_absorb != null)
                _absorb.AbsorbPressed -= OnPressed;
            Unsubscribe();
        }

        private void Track() {
            var manager = SkillManager_HTY.Instance;
            if (manager == null)
                manager = null;
            if (ReferenceEquals(manager, _manager))
                return;

            Unsubscribe();
            _manager = manager;
            if (_manager != null) {
                _manager.SkillChanged += OnSkillChanged;
                SfxHookLog.Connected("SkillManager_HTY.SkillChanged", "AbilityDiscard 직접, AbilityAbsorb는 HUD AcquireSfx 경유");
            }
        }

        private void Unsubscribe() {
            if (!ReferenceEquals(_manager, null))
                _manager.SkillChanged -= OnSkillChanged;
            _manager = null;
        }

        private void OnSkillChanged(SkillSo_HTY previous, SkillSo_HTY current) {
            _changed = true;
            // 들고 있던 능력이 사라지는 변화(버리기)는 획득 연출 대신 버리기 소리를 낸다.
            if (!ReferenceEquals(previous, null) && ReferenceEquals(current, null))
                SfxPlayer.Play(SfxKey.AbilityDiscard);
        }

        private void OnPressed() {
            var target = _absorb.Target;
            if (target == null)
                return;

            var provider = target.GetComponentInParent<GimmickSkillProvider>();
            _candidate = provider != null ? provider.gameObject : target.gameObject;
            _candidateAbility = provider != null ? HtySkillAbilitySource.SlotOf(_manager, provider.SkillData).Id : AbilityId.None;
            var bounds = WorldBounds.Of(_candidate);
            _candidateCenter = new Vector2(bounds.CenterX, bounds.CenterY);
            _pressedAt = Time.unscaledTime;
            _hasCandidate = true;
        }

        private void Raise(AcquireKind kind) {
            if (kind == AcquireKind.None)
                return;

            var recent = _hasCandidate && Time.unscaledTime - _pressedAt <= PressWindowSeconds;
            Acquired?.Invoke(new AcquireEvent(_ability.Slot, kind, recent, _candidateCenter.x, _candidateCenter.y));
        }

        private void Forget() {
            _hasCandidate = false;
            _candidate = null;
            _candidateAbility = AbilityId.None;
        }
    }
}

using System;
using UnityEngine;

namespace LDY.Script {
    public interface IAbilityGate {
        // 기믹 쪽에서 필요한 부분만 인터페이스로 분리
        bool CanUseAbilities { get; }
        bool AbilitiesEnabled { get; }
        event Action<bool> AbilitiesEnabledChanged;
        void SetAbilitiesEnabled(bool enabled);
    }

    [RequireComponent(typeof(PlayerInputLock))]
    public class PlayerAbilityGate : MonoBehaviour, IAbilityGate {
        [SerializeField] private bool abilitiesEnabled = true;

        private IInputLock _lock;

        private IInputLock Lock =>
            _lock ??= GetComponent<PlayerInputLock>().Lock;

        public bool AbilitiesEnabled => abilitiesEnabled;

        public bool CanUseAbilities =>
            abilitiesEnabled && !Lock.IsLocked;

        public event Action<bool> AbilitiesEnabledChanged;

        public void SetAbilitiesEnabled(bool enabled) {
            if (abilitiesEnabled == enabled)
                return;

            abilitiesEnabled = enabled;
            AbilitiesEnabledChanged?.Invoke(enabled);
        }
    }
}
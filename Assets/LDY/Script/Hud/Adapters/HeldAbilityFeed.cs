using System;
using LDY.Hud.Core;
using UnityEngine;

namespace LDY.Hud.Adapters {
    // 오브젝트마다 SkillManager를 따로 구독하지 않도록 한 번만 구독해서 공유
    // SkillManager가 아직 없으면 Poll이 느린 주기로 재탐색(구독 성공 후엔 이벤트로만 갱신)
    internal static class HeldAbilityFeed {
        private const float RetrySeconds = 0.5f;

        private static HtySkillAbilitySource _source;
        private static int _users;
        private static float _nextTry;

        public static AbilitySlotState Current => _source != null ? _source.Slot : AbilitySlotState.Empty;
        public static event Action<AbilitySlotState> Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() {
            _source?.Dispose();
            _source = null;
            _users = 0;
            _nextTry = 0f;
            Changed = null;
        }

        public static void Acquire() {
            if (_users++ > 0)
                return;

            _source = new HtySkillAbilitySource();
            _source.Changed += Forward;
            _nextTry = 0f;
        }

        public static void Release() {
            if (--_users > 0 || _source == null)
                return;

            _source.Changed -= Forward;
            _source.Dispose();
            _source = null;
            _users = 0;
        }

        // 매 프레임 호출 OK, 실제 탐색은 RetrySeconds마다 1회
        public static void Poll() {
            if (_source == null || Time.unscaledTime < _nextTry)
                return;

            _nextTry = Time.unscaledTime + RetrySeconds;
            _source.Refresh();
        }

        private static void Forward(AbilitySlotState slot) => Changed?.Invoke(slot);
    }
}

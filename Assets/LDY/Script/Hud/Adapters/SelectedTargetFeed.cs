using UnityEngine;

namespace LDY.Hud.Adapters {
    // R로 고른 대상. 태영 TargetSelector_HTY._currentTarget(공개 필드)을 읽는다. 선택기는 한 번 찾아 두고 없을 때만 느리게 다시 찾는다.
    internal static class SelectedTargetFeed {
        private const float RetrySeconds = 1f;

        private static TargetSelector_HTY _selector;
        private static float _nextTry;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() {
            _selector = null;
            _nextTry = 0f;
        }

        public static Transform Current {
            get {
                if (_selector == null && Time.unscaledTime >= _nextTry) {
                    _nextTry = Time.unscaledTime + RetrySeconds;
                    _selector = Object.FindFirstObjectByType<TargetSelector_HTY>();
                }

                return _selector != null ? _selector._currentTarget : null;
            }
        }
    }
}

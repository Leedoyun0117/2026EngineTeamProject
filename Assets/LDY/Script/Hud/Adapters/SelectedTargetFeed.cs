using UnityEngine;

namespace LDY.Hud.Adapters {
    // R로 고른 대상. TargetSelector_HTY._currentTarget(공개 필드) 읽음. 선택기는 캐싱, 없을 때만 느리게 재탐색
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

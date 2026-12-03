using System;
using UnityEngine;

namespace LDY.Flow {
    // 클리어 후 노드 이동 연출이 도는 동안 true. 플레이어 입력 잠금처럼 LDY.Flow가 볼 수 없는 쪽이 구독해서 잠그고 푼다.
    public static class ClearTransitionSignals {
        public static bool Active { get; private set; }
        public static event Action<bool> Changed;

        public static void Set(bool active) {
            if (Active == active) return;
            Active = active;
            Changed?.Invoke(active);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() {
            Active = false;
            Changed = null;
        }
    }
}

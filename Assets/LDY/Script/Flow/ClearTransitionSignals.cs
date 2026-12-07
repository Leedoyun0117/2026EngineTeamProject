using System;
using UnityEngine;

namespace LDY.Flow {
    // 클리어 후 노드 이동 연출 중 true. LDY.Flow가 참조할 수 없는 쪽(입력 잠금 등)이 구독해서 처리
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

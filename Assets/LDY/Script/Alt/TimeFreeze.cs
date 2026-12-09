using LDY.Hud.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.Script {
    // Alt 일시정지·획득 히트스톱 공용 timeScale 0 요청 창구. 씬 새로 열면 요청 초기화(로더가 timeScale 1로 맞춤)
    public static class TimeFreeze {
        private static readonly FreezeLedger Ledger = new FreezeLedger();

        public static bool IsFrozen => Ledger.IsFrozen;

        public static bool Holds(object owner) => Ledger.Holds(owner);

        public static void Hold(object owner) => Time.timeScale = Ledger.Hold(owner, Time.timeScale);

        public static void Release(object owner) => Time.timeScale = Ledger.Release(owner, Time.timeScale);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() {
            Ledger.Clear();
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) {
            if (mode == LoadSceneMode.Single)
                Ledger.Clear();
        }
    }
}

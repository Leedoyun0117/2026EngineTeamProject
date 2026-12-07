using LDY.PlayerLocate;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LDY.Script {
    // 팀원 프리팹 수정 방지용으로 씬 로드 시 씬에 놓인 본체 한 명에게만 부착
    // 프리팹에 안 구워서 런타임 복사 플레이어(HTY)는 파괴돼도 재시작 안 함
    internal static class PlayerDeathInstaller {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register() {
            SceneManager.sceneLoaded -= Attach;
            SceneManager.sceneLoaded += Attach;
        }

        private static void Attach(Scene scene, LoadSceneMode mode) {
            var player = PrimaryPlayerLocator.Find();
            if (player != null && !player.TryGetComponent<PlayerDeath>(out _))
                player.AddComponent<PlayerDeath>();
        }
    }
}

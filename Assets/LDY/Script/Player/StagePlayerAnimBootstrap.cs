using UnityEngine;

namespace LDY.Script {
    // 루트 프리팹 수정 없이 필요한 어댑터를 런타임 부착
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(PlayerRenderer))]
    public class StagePlayerAnimBootstrap : MonoBehaviour {
        private void Awake() {
            var root = transform.parent != null ? transform.parent.gameObject : null;
            if (root == null) {
                Debug.LogError("[StagePlayerAnimBootstrap] 부모(플레이어 루트)가 없음", this);
                enabled = false;
                return;
            }

            var source = GetOrAdd<JJBPlayerMotionSource>(root);
            var pose = GetOrAdd<PlayerPoseRelay>(root);
            var box = GetOrAdd<BoxPoseProbe>(root);
            GetOrAdd<PlayerMoveLoop>(root);
            GetOrAdd<PlayerJumpSfx>(root);
            GetComponent<PlayerRenderer>().Initialize(source, null, pose, pose, pose, box);
        }

        private static T GetOrAdd<T>(GameObject host) where T : Component {
            return host.TryGetComponent<T>(out var existing) ? existing : host.AddComponent<T>();
        }
    }
}

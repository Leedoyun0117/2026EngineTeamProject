using UnityEngine;

namespace LDY.Background {
    // 바탕화면 루트. 카메라 위치·화면 크기를 읽어 각 층에 넘긴다.
    // CinemachineBrain(기본 실행 순서 0, LateUpdate에서 카메라 이동) 다음에 돌도록 실행 순서를 뒤로 둔다.
    //
    // 편집 모드 미리보기에서 씬이 dirty 되지 않게 하는 방법:
    //  1) 층은 계산값이 현재값과 다를 때만 쓴다. 저장된 씬을 다시 열면 같은 값이 나오므로 아무것도 쓰지 않는다.
    //  2) 편집 모드에서는 Game 뷰 비율 대신 고정 비율(EditPreviewAspect)로 크기를 계산한다.
    //     Game 뷰 창 크기만 바꿨을 때 값이 바뀌어 dirty 되는 일이 없다.
    //  3) 프리팹 편집 화면·프리뷰 씬, 다른 씬의 카메라에는 반응하지 않는다.
    //  값이 바뀌는 건 사람이 카메라·배율·p를 직접 바꿨을 때뿐이고, 그때는 이미 씬이 dirty 상태다.
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(ExecutionOrder)]
    public sealed class WallpaperParallax : MonoBehaviour {
        public const int ExecutionOrder = 10000;
        public const int DefaultScale = 2;
        public const float EditPreviewAspect = 21f / 9f;

        [Tooltip("비우면 Camera.main")]
        [SerializeField] private Camera targetCamera;
        [Tooltip("두 층 공통 정수 배율")]
        [SerializeField, Min(1)] private int scale = DefaultScale;
        [SerializeField] private WallpaperLayer[] layers = new WallpaperLayer[0];

        public int Scale => scale;
        public WallpaperLayer[] Layers => layers;

        public void Configure(int pixelScale, WallpaperLayer[] wallpaperLayers) {
            scale = Mathf.Max(1, pixelScale);
            layers = wallpaperLayers;
        }

        private void LateUpdate() => Refresh();

        public void Refresh() {
            if (!CanRun()) return;
            var cam = ResolveCamera();
            if (cam == null || !cam.orthographic) return;

            var position = (Vector2)cam.transform.position;
            var aspect = Application.isPlaying ? cam.aspect : EditPreviewAspect;
            foreach (var layer in layers)
                if (layer != null)
                    layer.Follow(position, cam.orthographicSize, aspect, scale);
        }

        private Camera ResolveCamera() {
            var cam = targetCamera != null ? targetCamera : Camera.main;
            if (cam == null) return null;
            if (!Application.isPlaying && cam.gameObject.scene != gameObject.scene) return null;
            return cam;
        }

        private bool CanRun() {
#if UNITY_EDITOR
            if (!Application.isPlaying && UnityEditor.SceneManagement.EditorSceneManager.IsPreviewScene(gameObject.scene))
                return false;
#endif
            return gameObject.scene.IsValid();
        }
    }
}

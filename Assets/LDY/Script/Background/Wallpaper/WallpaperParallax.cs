using UnityEngine;

namespace LDY.Background {
    // 카메라 위치·화면 크기를 읽어 각 층에 전달하는 루트
    // CinemachineBrain(실행 순서 0, LateUpdate에서 이동) 뒤에 돌아야 해서 실행 순서를 뒤로 뺌
    //
    // 편집 모드 미리보기 dirty 방지책:
    //  1) 계산값이 현재값과 다를 때만 기록. 저장된 씬을 다시 열면 같은 값이라 아무것도 안 씀
    //  2) 편집 모드에선 Game 뷰 비율 대신 고정 비율(EditPreviewAspect)로 계산
    //     Game 뷰 창 크기만 바꿔도 값이 변해 dirty 되는 걸 막음
    //  3) 프리팹 편집 화면·프리뷰 씬·다른 씬 카메라엔 반응 안 함
    //  값이 바뀌는 건 사람이 카메라·배율·p를 직접 바꿨을 때뿐이고 그땐 이미 dirty 상태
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

using LDY.Background.Core;
using UnityEngine;

namespace LDY.Background {
    // 화면 + 타일 2장 크기 Tiled 스프라이트를 카메라 근처에 타일 단위로 감아 배치
    // 타일 크기 = 스프라이트 bounds(그림 크기 / PPU) × 배율
    // 편집 모드 dirty 방지 - 값이 실제로 바뀔 때만 기록
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class WallpaperLayer : MonoBehaviour {
        public enum VerticalMode {
            // 가로·세로 반복 + 패럴랙스(아이콘 층)
            Repeat,
            // 가로만 반복(패럴랙스). 세로는 그림 한 장을 화면 높이로 맞춰 고정(위아래 그라데이션 띠)
            FitScreen
        }

        private const float Tolerance = 1e-5f;
        private const float FitOverscan = 0.05f; // 칸 단위. PPU 40 기준 위아래 2px

        [Tooltip("0 = 월드에 고정, 1 = 화면에 고정")]
        [SerializeField, Range(0f, 1f)] private float parallax = 0.95f;
        [Tooltip("Repeat = 세로도 반복. FitScreen = 세로는 화면 높이에 맞춰 고정하고 가로만 반복")]
        [SerializeField] private VerticalMode vertical = VerticalMode.Repeat;

        private SpriteRenderer _renderer;

        public float Parallax => parallax;
        public VerticalMode Vertical => vertical;

        public void Configure(float parallaxFactor) => parallax = Mathf.Clamp01(parallaxFactor);

        public void ConfigureVertical(VerticalMode mode) => vertical = mode;

        public void Follow(Vector2 camera, float orthoSize, float aspect, int scale) {
            if (_renderer == null) _renderer = GetComponent<SpriteRenderer>();
            var sprite = _renderer.sprite;
            if (sprite == null || scale < 1 || orthoSize <= 0f) return;

            var spriteSize = (Vector2)sprite.bounds.size;
            if (spriteSize.x <= 0f || spriteSize.y <= 0f) return;

            if (vertical == VerticalMode.FitScreen) {
                FollowFitScreen(camera, orthoSize, aspect, scale, spriteSize);
                return;
            }

            var tile = spriteSize * scale;
            var extent = WallpaperMath.TiledSize(orthoSize, aspect, tile.x, tile.y);

            SetScale(new Vector3(scale, scale, 1f));
            SetSize(new Vector2(extent.Width / scale, extent.Height / scale));
            SetPosition(new Vector2(
                WallpaperMath.WrapPosition(camera.x, parallax, tile.x),
                WallpaperMath.WrapPosition(camera.y, parallax, tile.y)));
        }

        // 가로는 Repeat와 같은 정수 배율·감기. 세로는 한 장을 화면 높이로 늘려 카메라 y에 둠
        // 띠가 가로줄 무늬라 세로 배율이 정수가 아니어도 줄 높이 차이는 1px 미만
        private void FollowFitScreen(Vector2 camera, float orthoSize, float aspect, int scale, Vector2 spriteSize) {
            var tileX = spriteSize.x * scale;
            var extent = WallpaperMath.TiledSize(orthoSize, aspect, tileX, orthoSize * 2f);

            // 위아래 반올림 틈 방지로 화면보다 FitOverscan만큼 크게
            SetScale(new Vector3(scale, WallpaperMath.FitScreenScale(orthoSize + FitOverscan, spriteSize.y), 1f));
            SetSize(new Vector2(extent.Width / scale, spriteSize.y));
            SetPosition(new Vector2(WallpaperMath.WrapPosition(camera.x, parallax, tileX), camera.y));
        }

        private void SetScale(Vector3 wanted) {
            if (!Near(transform.localScale, wanted)) transform.localScale = wanted;
        }

        private void SetSize(Vector2 size) {
            if (_renderer.drawMode == SpriteDrawMode.Simple) _renderer.drawMode = SpriteDrawMode.Tiled;
            if (!Near(_renderer.size, size)) _renderer.size = size;
        }

        private void SetPosition(Vector2 position) {
            var current = transform.position;
            var wanted = new Vector3(position.x, position.y, current.z);
            if (!Near(current, wanted)) transform.position = wanted;
        }

        private static bool Near(Vector3 a, Vector3 b) =>
            Mathf.Abs(a.x - b.x) <= Tolerance && Mathf.Abs(a.y - b.y) <= Tolerance && Mathf.Abs(a.z - b.z) <= Tolerance;
    }
}

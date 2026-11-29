using LDY.Background.Core;
using UnityEngine;

namespace LDY.Background {
    // 바탕화면 한 층. 카메라 화면 + 타일 2장 크기의 Tiled 스프라이트를 카메라 근처에 타일 단위로 감아 놓는다.
    // 값이 실제로 바뀔 때만 쓴다(편집 모드에서 씬이 dirty 되지 않게).
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class WallpaperLayer : MonoBehaviour {
        private const float Tolerance = 1e-5f;

        [Tooltip("0 = 월드에 고정, 1 = 화면에 고정")]
        [SerializeField, Range(0f, 1f)] private float parallax = 0.95f;

        private SpriteRenderer _renderer;

        public float Parallax => parallax;

        public void Configure(float parallaxFactor) => parallax = Mathf.Clamp01(parallaxFactor);

        public void Follow(Vector2 camera, float orthoSize, float aspect, int scale) {
            if (_renderer == null) _renderer = GetComponent<SpriteRenderer>();
            var sprite = _renderer.sprite;
            if (sprite == null || scale < 1) return;

            var spriteSize = (Vector2)sprite.bounds.size;
            if (spriteSize.x <= 0f || spriteSize.y <= 0f) return;
            var tile = spriteSize * scale;
            var extent = WallpaperMath.TiledSize(orthoSize, aspect, tile.x, tile.y);

            SetScale(scale);
            SetSize(new Vector2(extent.Width / scale, extent.Height / scale));
            SetPosition(new Vector2(
                WallpaperMath.WrapPosition(camera.x, parallax, tile.x),
                WallpaperMath.WrapPosition(camera.y, parallax, tile.y)));
        }

        private void SetScale(int scale) {
            var wanted = new Vector3(scale, scale, 1f);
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

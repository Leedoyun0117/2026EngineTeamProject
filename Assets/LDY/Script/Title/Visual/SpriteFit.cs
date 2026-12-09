using UnityEngine;

namespace LDY.Script {
    // 원본 크기가 달라도 목표 크기에 맞게 스케일 결정. 부모 스케일 없음 가정
    public static class SpriteFit {
        public static void Stretch(SpriteRenderer renderer, Vector2 target) {
            var size = SizeOf(renderer);
            if (size.x <= 0f || size.y <= 0f)
                return;

            renderer.transform.localScale = new Vector3(target.x / size.x, target.y / size.y, 1f);
        }

        public static void Contain(SpriteRenderer renderer, Vector2 target) {
            var size = SizeOf(renderer);
            if (size.x <= 0f || size.y <= 0f)
                return;

            var scale = Mathf.Min(target.x / size.x, target.y / size.y);
            renderer.transform.localScale = new Vector3(scale, scale, 1f);
        }

        private static Vector2 SizeOf(SpriteRenderer renderer) {
            return renderer.sprite != null ? renderer.sprite.bounds.size : Vector2.zero;
        }
    }
}
using System.Collections.Generic;

namespace LDY.Alt.Core {
    // Alt 동안 비운 추적 대상 보관·복원. 엔진 의존 없음
    // - 같은 키 두 번 Hold해도 첫 값만 유지(두 번째는 이미 비워진 값일 수 있음)
    // - Drain은 전부 한 번 반환 후 비움
    public sealed class FollowHold<TKey, TValue> {
        private readonly List<KeyValuePair<TKey, TValue>> _items = new List<KeyValuePair<TKey, TValue>>();
        private readonly HashSet<TKey> _keys = new HashSet<TKey>();

        public int Count => _items.Count;
        public bool IsHolding => _items.Count > 0;

        // 이미 있는 키면 false(값 유지)
        public bool Hold(TKey key, TValue current) {
            if (!_keys.Add(key)) return false;
            _items.Add(new KeyValuePair<TKey, TValue>(key, current));
            return true;
        }

        public IReadOnlyList<KeyValuePair<TKey, TValue>> Drain() {
            var result = _items.ToArray();
            _items.Clear();
            _keys.Clear();
            return result;
        }
    }

    // 마우스 화면 좌표 → 카메라 픽셀 좌표. 엔진 의존 없음
    // - 일반 카메라: rect 안으로 클램프
    // - RenderTexture 카메라: 영역이 텍스처 크기라 화면 → 텍스처 비율로 먼저 축소
    // - 창 밖·비정상 값(NaN, 무한대, 화면 0)은 false → 호출부가 마지막 값 사용
    public static class PointerMapper {
        public static bool TryMap(float mouseX, float mouseY, float screenWidth, float screenHeight,
            float rectX, float rectY, float rectWidth, float rectHeight, bool renderTexture,
            out float pixelX, out float pixelY) {
            pixelX = pixelY = 0f;
            if (!IsFinite(mouseX) || !IsFinite(mouseY) || !(screenWidth > 0f) || !(screenHeight > 0f) ||
                !(rectWidth > 0f) || !(rectHeight > 0f)) return false;

            if (renderTexture) {
                rectX = 0f;
                rectY = 0f;
                mouseX *= rectWidth / screenWidth;
                mouseY *= rectHeight / screenHeight;
            }

            pixelX = Clamp(mouseX, rectX, rectX + rectWidth);
            pixelY = Clamp(mouseY, rectY, rectY + rectHeight);
            return true;
        }

        private static bool IsFinite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);

        private static float Clamp(float v, float min, float max) => v < min ? min : v > max ? max : v;
    }
}

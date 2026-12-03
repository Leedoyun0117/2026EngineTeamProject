using System.Collections.Generic;

namespace LDY.Alt.Core {
    // Alt 동안 멈춘 카메라 추적 대상을 기억했다가 돌려준다. 엔진을 모른다.
    // - 같은 키를 두 번 멈춰도 처음 값만 기억한다(두 번째 값은 이미 비워진 값일 수 있다).
    // - Drain은 기억한 모든 항목을 한 번만 돌려주고 비운다.
    public sealed class FollowHold<TKey, TValue> {
        private readonly List<KeyValuePair<TKey, TValue>> _items = new List<KeyValuePair<TKey, TValue>>();
        private readonly HashSet<TKey> _keys = new HashSet<TKey>();

        public int Count => _items.Count;
        public bool IsHolding => _items.Count > 0;

        // 새로 기억했으면 true. 이미 기억한 키면 false(값은 그대로).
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

    // 마우스 화면 좌표를 카메라 픽셀 좌표로 바꾼다. 엔진을 모른다.
    // - 일반 카메라: 카메라 영역(rect) 안으로 자른다.
    // - RenderTexture 카메라: 영역이 화면이 아니라 텍스처 크기라서 화면 → 텍스처 비율로 먼저 줄인다.
    // - 창 밖/비정상 값(NaN, 무한대, 화면 크기 0)은 false를 돌려 호출자가 마지막 값을 쓰게 한다.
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

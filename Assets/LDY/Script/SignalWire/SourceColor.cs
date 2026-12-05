using UnityEngine;

namespace LDY.SignalWire {
    // 소스(버튼 등) 스프라이트의 대표 색을 읽는다. 텍스처가 읽기 불가이거나 색이 흐릿하면 false(팔레트를 쓴다).
    internal static class SourceColor {
        public static bool TryRead(GameObject source, out Color color) {
            color = default;
            if (source == null) return false;
            var sr = source.GetComponentInChildren<SpriteRenderer>(true);
            if (sr == null || sr.sprite == null || sr.sprite.texture == null) return false;
            try {
                var sprite = sr.sprite;
                var tex = sprite.texture;
                if (!tex.isReadable) return false;
                var r = sprite.textureRect;
                var pixels = tex.GetPixels(Mathf.FloorToInt(r.x), Mathf.FloorToInt(r.y), Mathf.FloorToInt(r.width), Mathf.FloorToInt(r.height));
                float sum = 0f, h = 0f, s = 0f;
                var count = 0;
                foreach (var p in pixels) {
                    if (p.a < 0.8f) continue;
                    Color.RGBToHSV(p, out var ph, out var ps, out var pv);
                    if (ps < 0.3f || pv < 0.35f) continue;
                    var weight = ps * pv;
                    // 색상은 원형이라 단위 벡터로 평균한다.
                    h += Mathf.Cos(ph * Mathf.PI * 2f) * weight;
                    s += Mathf.Sin(ph * Mathf.PI * 2f) * weight;
                    sum += weight;
                    count++;
                }

                if (count < 6 || sum <= 0f) return false;
                var hue = Mathf.Atan2(s / sum, h / sum) / (Mathf.PI * 2f);
                if (hue < 0f) hue += 1f;
                color = Color.HSVToRGB(hue, 0.7f, 1f);
                return true;
            }
            catch (UnityException) {
                return false;
            }
        }
    }
}

using System;
using System.Collections.Generic;

namespace LDY.Hud.Core {
    // 픽셀 격자 위의 한 칸(스프라이트 픽셀 단위 오프셋).
    public readonly struct PixelCell : IEquatable<PixelCell> {
        public PixelCell(int x, int y) {
            X = x;
            Y = y;
        }

        public int X { get; }
        public int Y { get; }

        public bool Equals(PixelCell other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is PixelCell other && Equals(other);
        public override int GetHashCode() => X * 397 ^ Y;
    }

    // 능력 표시 외곽선의 굵기(복제 스프라이트를 미는 칸 목록)와 색 진하기.
    public static class OutlineStyleRules {
        public const int MaxWidth = 3;

        private static readonly Dictionary<int, PixelCell[]> Cache = new Dictionary<int, PixelCell[]>();

        // 선택된 대상은 기본 굵기에 selectedExtra를 더한다. 1..MaxWidth로 자른다.
        public static int Width(bool selected, int baseWidth, int selectedExtra) {
            var width = Math.Max(1, baseWidth) + (selected ? Math.Max(0, selectedExtra) : 0);
            return Math.Min(MaxWidth, width);
        }

        // 원점에서 width칸 안(둥근 정사각 근사)의 모든 칸. width 1은 상하좌우 4칸이라 예전 얇은 선과 같다.
        public static IReadOnlyList<PixelCell> Offsets(int width) {
            width = Math.Max(1, Math.Min(MaxWidth, width));
            lock (Cache) {
                if (Cache.TryGetValue(width, out var cached))
                    return cached;

                var list = new List<PixelCell>();
                for (var y = -width; y <= width; y++) {
                    for (var x = -width; x <= width; x++) {
                        var squared = x * x + y * y;
                        if (squared > 0 && 2 * squared <= 2 * width * width + width)
                            list.Add(new PixelCell(x, y));
                    }
                }

                var array = list.ToArray();
                Cache[width] = array;
                return array;
            }
        }

        // strength 0이면 그대로. 올릴수록 채도를 키우고 밝기를 1쪽으로 끌어올려 작은 스프라이트에서도 또렷하게 만든다.
        public static void Strengthen(float r, float g, float b, float strength, out float outR, out float outG, out float outB) {
            strength = Clamp01(strength);
            if (strength <= 0f) {
                outR = r;
                outG = g;
                outB = b;
                return;
            }

            RgbToHsv(r, g, b, out var h, out var s, out var v);
            s = Clamp01(s * (1f + strength));
            v = Clamp01(v + (1f - v) * strength * 0.5f);
            HsvToRgb(h, s, v, out outR, out outG, out outB);
        }

        private static float Clamp01(float value) => value < 0f ? 0f : value > 1f ? 1f : value;

        private static void RgbToHsv(float r, float g, float b, out float h, out float s, out float v) {
            var max = Math.Max(r, Math.Max(g, b));
            var min = Math.Min(r, Math.Min(g, b));
            var delta = max - min;
            v = max;
            s = max <= 0f ? 0f : delta / max;
            if (delta <= 0f) {
                h = 0f;
                return;
            }

            if (max == r)
                h = ((g - b) / delta + 6f) % 6f;
            else if (max == g)
                h = (b - r) / delta + 2f;
            else
                h = (r - g) / delta + 4f;
            h /= 6f;
        }

        private static void HsvToRgb(float h, float s, float v, out float r, out float g, out float b) {
            var scaled = h * 6f;
            var sector = (int)Math.Floor(scaled) % 6;
            var f = scaled - (float)Math.Floor(scaled);
            var p = v * (1f - s);
            var q = v * (1f - f * s);
            var t = v * (1f - (1f - f) * s);
            switch (sector) {
                case 0: r = v; g = t; b = p; break;
                case 1: r = q; g = v; b = p; break;
                case 2: r = p; g = v; b = t; break;
                case 3: r = p; g = q; b = v; break;
                case 4: r = t; g = p; b = v; break;
                default: r = v; g = p; b = q; break;
            }
        }
    }
}

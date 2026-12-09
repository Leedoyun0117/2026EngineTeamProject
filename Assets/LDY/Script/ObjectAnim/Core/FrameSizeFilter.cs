using System.Collections.Generic;

namespace LDY.ObjectAnim {
    public readonly struct FrameSize {
        public FrameSize(float width, float height, bool blank) {
            Width = width;
            Height = height;
            Blank = blank;
        }

        public float Width { get; }
        public float Height { get; }
        public bool Blank { get; }
    }

    // Tiled·Sliced는 스프라이트 사각형 크기 = 타일 간격이라 첫 프레임과 크기가 다르면 무늬가 밀림 →
    // 그런 프레임은 직전 표시 프레임으로 대체. 빈 프레임은 그대로 비움
    public static class FrameSizeFilter {
        private const float Epsilon = 0.001f;

        // 프레임별 실제 표시할 번호
        public static int[] Substitute(IReadOnlyList<FrameSize> frames) {
            var map = new int[frames.Count];
            var reference = -1;
            var lastShown = -1;
            for (var i = 0; i < frames.Count; i++) {
                var f = frames[i];
                if (f.Blank) {
                    map[i] = i;
                    continue;
                }

                if (reference < 0) {
                    reference = i;
                    lastShown = i;
                    map[i] = i;
                    continue;
                }

                var r = frames[reference];
                var same = System.Math.Abs(f.Width - r.Width) <= Epsilon && System.Math.Abs(f.Height - r.Height) <= Epsilon;
                if (same) lastShown = i;
                map[i] = same ? i : lastShown;
            }

            return map;
        }
    }
}

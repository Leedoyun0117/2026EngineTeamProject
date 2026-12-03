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

    // Tiled·Sliced 렌더러는 스프라이트 사각형 크기가 타일 간격이다. 첫 프레임과 크기가 다른 프레임을 그대로 보여 주면 무늬가 밀리므로,
    // 그런 프레임은 직전에 보여 준 프레임으로 대신한다. 빈 프레임은 그대로 비운다.
    public static class FrameSizeFilter {
        private const float Epsilon = 0.001f;

        // 반환: 프레임마다 실제로 보여 줄 프레임 번호.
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

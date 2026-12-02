using System;
using System.Collections.Generic;

namespace LDY.Hud.Core {
    // 멈춘 대상 둘레 테두리 표시의 칸 규칙. 칸 좌표는 w×h 칸 격자의 (0,0)=왼쪽 아래.
    public static class StopRingRules {
        // 테두리 칸을 위쪽 가운데에서 시작해 반시계(왼쪽)로 한 바퀴 도는 순서로 돌려준다. 중복 없이 2w+2h-4칸(w,h는 최소 2).
        // 가로가 짝수면 위쪽 가운데 두 칸 중 왼쪽 칸에서 시작한다.
        public static PixelCell[] Perimeter(int width, int height) {
            width = Math.Max(2, width);
            height = Math.Max(2, height);
            var startX = (width - 1) / 2;
            var cells = new List<PixelCell>(2 * width + 2 * height - 4);
            for (var x = startX; x >= 0; x--)
                cells.Add(new PixelCell(x, height - 1));
            for (var y = height - 2; y >= 0; y--)
                cells.Add(new PixelCell(0, y));
            for (var x = 1; x < width; x++)
                cells.Add(new PixelCell(x, 0));
            for (var y = 1; y < height; y++)
                cells.Add(new PixelCell(width - 1, y));
            for (var x = width - 2; x > startX; x--)
                cells.Add(new PixelCell(x, height - 1));
            return cells.ToArray();
        }

        // 진행도(0..1)에서 채울 칸 수. 1 이상이면 전부, 0 이하나 NaN이면 0. 한 칸 단위로만 늘어난다(보간 없음).
        public static int FilledCells(float progress, int total) {
            if (total <= 0 || float.IsNaN(progress) || progress <= 0f)
                return 0;
            if (progress >= 1f)
                return total;

            return Math.Min(total, (int)Math.Floor(progress * total + 1e-5f));
        }

        // 일정한 간격으로 도는 점선 장식. step이 1 늘 때마다 무늬가 순서 방향(반시계)으로 한 칸 간다.
        public static bool MarqueeLit(int index, int step, int spacing, int dash) {
            if (spacing <= 0)
                return true;

            var phase = ((index - step) % spacing + spacing) % spacing;
            return phase < Math.Max(0, Math.Min(dash, spacing));
        }

        public static int MarqueeStep(float time, float stepSeconds) =>
            stepSeconds <= 0f ? 0 : (int)Math.Floor(time / stepSeconds);
    }

    // 진행 표시가 들어올 자리. HTY가 남은 시간을 공개하면 이 값을 채우고, 지금은 HasProgress=false(점선 장식)로 둔다.
    public readonly struct StopProgress {
        public static readonly StopProgress None = default;

        public StopProgress(float fraction) {
            HasProgress = true;
            Fraction = fraction;
        }

        public bool HasProgress { get; }
        public float Fraction { get; }
    }
}

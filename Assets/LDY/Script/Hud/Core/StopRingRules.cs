using System;
using System.Collections.Generic;

namespace LDY.Hud.Core {
    // 멈춘 대상 테두리 칸 규칙. 좌표는 w×h 격자의 (0,0) = 좌하단
    public static class StopRingRules {
        // 위쪽 중앙에서 시작해 반시계로 한 바퀴. 중복 없이 2w+2h-4칸(w,h 최소 2)
        // 가로가 짝수면 위쪽 중앙 두 칸 중 왼쪽에서 시작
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

        // 1 이상이면 전부, 0 이하·NaN이면 0. 한 칸 단위로만 증가(보간 없음)
        public static int FilledCells(float progress, int total) {
            if (total <= 0 || float.IsNaN(progress) || progress <= 0f)
                return 0;
            if (progress >= 1f)
                return total;

            return Math.Min(total, (int)Math.Floor(progress * total + 1e-5f));
        }

        // step이 1 늘 때마다 무늬가 반시계로 한 칸 이동
        public static bool MarqueeLit(int index, int step, int spacing, int dash) {
            if (spacing <= 0)
                return true;

            var phase = ((index - step) % spacing + spacing) % spacing;
            return phase < Math.Max(0, Math.Min(dash, spacing));
        }

        public static int MarqueeStep(float time, float stepSeconds) =>
            stepSeconds <= 0f ? 0 : (int)Math.Floor(time / stepSeconds);
    }

    // 진행 표시 자리. HTY가 남은 시간을 공개하면 채울 것, 지금은 HasProgress=false(점선 장식)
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

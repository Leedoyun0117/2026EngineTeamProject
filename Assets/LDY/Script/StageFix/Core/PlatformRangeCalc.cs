using System;

namespace LDY.StageFix.Core {
    public readonly struct AxisRange {
        public AxisRange(float min, float max) {
            Min = min;
            Max = max;
        }

        public float Min { get; }
        public float Max { get; }
        public bool Valid => Max >= Min;
    }

    // 이동 방향으로 지형(고체 칸)에 닿기 직전까지를 왕복 범위로
    // 칸 = floor(월드). 발판이 걸친 열(세로)·줄(가로) 중 한 칸이라도 고체면 막힘
    public static class PlatformRangeCalc {
        public const float Margin = 0.02f;

        // 반환 값은 발판 중심 월드 좌표 범위
        // limitMin·limitMax = 이동 축 사용 가능 칸 번호(맵 경계). isSolid(x칸, y칸)
        public static AxisRange Compute(bool vertical, float centerX, float centerY, float halfW, float halfH,
            Func<int, int, bool> isSolid, int limitMin, int limitMax) {
            var along = vertical ? centerY : centerX;
            var halfAlong = vertical ? halfH : halfW;
            var acrossCenter = vertical ? centerX : centerY;
            var halfAcross = vertical ? halfW : halfH;

            var acrossFrom = (int)Math.Floor(acrossCenter - halfAcross + 0.001f);
            var acrossTo = (int)Math.Floor(acrossCenter + halfAcross - 0.001f);
            if (acrossTo < acrossFrom)
                acrossTo = acrossFrom;

            bool Blocked(int a) {
                for (var c = acrossFrom; c <= acrossTo; c++) {
                    var solid = vertical ? isSolid(c, a) : isSolid(a, c);
                    if (solid)
                        return true;
                }

                return false;
            }

            var start = (int)Math.Floor(along);
            var max = (limitMax + 1) - halfAlong - Margin;
            for (var k = start + 1; k <= limitMax; k++) {
                if (!Blocked(k))
                    continue;
                max = k - halfAlong - Margin;
                break;
            }

            var min = limitMin + halfAlong + Margin;
            for (var k = start - 1; k >= limitMin; k--) {
                if (!Blocked(k))
                    continue;
                min = (k + 1) + halfAlong + Margin;
                break;
            }

            if (min > along) min = along;
            if (max < along) max = along;
            return new AxisRange(min, max);
        }

        // 세로 발판 전용: 근처 열(양옆 nearColumns칸)에 위층 바닥이 있고 발판 열에 구멍이 뚫려 있으면,
        // 발판 윗면 = 그 바닥 윗면 높이까지만(중심 = 바닥 윗면 - halfH). 구멍 없으면 Compute와 동일
        public static AxisRange ComputeVertical(float centerX, float centerY, float halfW, float halfH,
            Func<int, int, bool> isSolid, int limitMin, int limitMax, int nearColumns, out bool holeFound, out float floorTop) {
            var baseRange = Compute(true, centerX, centerY, halfW, halfH, isSolid, limitMin, limitMax);
            holeFound = false;
            floorTop = 0f;

            var from = (int)Math.Floor(centerX - halfW + 0.001f);
            var to = (int)Math.Max(from, Math.Floor(centerX + halfW - 0.001f));
            bool Side(int row) {
                for (var d = 1; d <= nearColumns; d++)
                    if (isSolid(from - d, row) || isSolid(to + d, row))
                        return true;
                return false;
            }

            bool Column(int row) {
                for (var c = from; c <= to; c++)
                    if (isSolid(c, row))
                        return true;
                return false;
            }

            var start = (int)Math.Floor(centerY);
            for (var k = start + 1; k <= limitMax; k++) {
                if (Column(k))
                    break; // 구멍 없이 막힘: 기존 규칙
                // 옆 칸이 이 줄에서 새로 고체가 되면 바닥 아랫면(옆벽처럼 이어진 건 스킵)
                if (!Side(k) || Side(k - 1))
                    continue;

                var top = k;
                while (top + 1 <= limitMax && top - k < 8 && Side(top + 1))
                    top++;
                floorTop = top + 1;
                holeFound = true;
                break;
            }

            if (!holeFound)
                return baseRange;

            var max = Math.Min(baseRange.Max, floorTop - halfH);
            if (max < centerY) max = centerY;
            return new AxisRange(baseRange.Min, max);
        }

        // 범위가 비었거나 맵 밖이거나 지형 범위보다 넓으면 재설정
        public static bool NeedsFix(bool hasRange, float min, float max, AxisRange computed) {
            if (!hasRange || max < min)
                return true;
            return min < computed.Min - 0.05f || max > computed.Max + 0.05f;
        }

        // 범위 끝 도달 + 그쪽으로 이동 중이면 반전
        public static bool ShouldReverse(float position, float direction, float min, float max) {
            if (direction > 0f && position >= max - 0.0005f) return true;
            return direction < 0f && position <= min + 0.0005f;
        }
    }
}

using System;

namespace LDY.Flow.Core {
    public enum TvDirection {
        None,
        Closing, // 밝기 1 → 0
        Opening // 0 → 1
    }

    // 브라운관 꺼짐/켜짐 진행도. 1 = 켜짐, 0 = 완전 꺼짐. 엔진 의존 없음
    // 값 하나만 오르내려서 켜지는 도중 다시 꺼져도(켜짐 첫 0.25초 안에 사망 등) 현재 모양에서 이어서 꺼짐
    public sealed class TvOpenness {
        public float Value { get; private set; } = 1f;
        public TvDirection Direction { get; private set; }

        public bool IsClosed => Value <= 0f;

        // 꺼지기 시작한 순간부턴 값이 아직 1이어도 켜진 걸로 안 침
        public bool IsOpen => Value >= 1f && Direction != TvDirection.Closing;

        public void Close() => Direction = IsClosed ? TvDirection.None : TvDirection.Closing;

        public void Open() => Direction = Value >= 1f ? TvDirection.None : TvDirection.Opening;

        // 연출 없이 즉시 꺼짐 - 다른 연출이 화면을 가리는 동안 몰래 꺼 뒀다가 곧 Open으로 켜는 용도
        public void SnapClosed() {
            Value = 0f;
            Direction = TvDirection.None;
        }

        public void SnapOpen() {
            Value = 1f;
            Direction = TvDirection.None;
        }

        // 시간 0 이하면 그 방향은 즉시 완료
        public void Tick(float deltaSeconds, float offSeconds, float onSeconds) {
            var step = Math.Max(0f, deltaSeconds);
            if (Direction == TvDirection.Closing) {
                Value = offSeconds <= 0f ? 0f : Math.Max(0f, Value - step / offSeconds);
                if (Value <= 0f) Direction = TvDirection.None;
            }
            else if (Direction == TvDirection.Opening) {
                Value = onSeconds <= 0f ? 1f : Math.Min(1f, Value + step / onSeconds);
                if (Value >= 1f) Direction = TvDirection.None;
            }
        }
    }

    // 화면에 아직 보이는 창(정수 격자, 좌하단 기준). 바깥은 검은 막
    public readonly struct TvWindow {
        public readonly bool Visible;
        public readonly int Left;
        public readonly int Right;
        public readonly int Bottom;
        public readonly int Top;

        // 줄·점으로 줄어든 구간은 밝은 흰색(꺼지는 브라운관의 마지막 빛)
        public readonly bool Bright;

        public TvWindow(int left, int right, int bottom, int top, bool bright) {
            Visible = true;
            Left = left;
            Right = right;
            Bottom = bottom;
            Top = top;
            Bright = bright;
        }

        public int Width => Right - Left;
        public int Height => Top - Bottom;
    }

    // openness → 보이는 창 모양
    // 1 → LineSplit: 가로 유지, 세로가 줄어 가로 한 줄로
    // LineSplit → 0: 그 줄이 중앙 점으로 모임. 0이면 안 보임. 켜질 땐 역순
    public static class TvShape {
        public const float LineSplit = 0.3f;
        public const int LineUnits = 1;
        public const int BrightHeight = 3;

        public static TvWindow Compute(float openness, int width, int height) {
            if (width <= 0 || height <= 0 || openness <= 0f) return default;
            var open = Math.Min(1f, openness);

            float widthFraction;
            float heightFraction;
            if (open < LineSplit) {
                widthFraction = open / LineSplit;
                heightFraction = 0f;
            }
            else {
                widthFraction = 1f;
                heightFraction = UiSlideMath.EaseOutCubic((open - LineSplit) / (1f - LineSplit));
            }

            var visibleWidth = Extent(width, widthFraction);
            var visibleHeight = Extent(height, heightFraction);
            var left = (width - visibleWidth) / 2;
            var bottom = (height - visibleHeight) / 2;
            var bright = open < 1f && visibleHeight <= BrightHeight;
            return new TvWindow(left, left + visibleWidth, bottom, bottom + visibleHeight, bright);
        }

        private static int Extent(int full, float fraction) {
            if (fraction >= 1f) return full;
            var value = (int)Math.Round(full * fraction, MidpointRounding.AwayFromZero);
            return Math.Max(LineUnits, Math.Min(full, value));
        }
    }

    // 640x360 기준 정수 배율만 허용(PauseScale과 같은 규칙인데 Flow가 Pause를 참조 안 해서 따로 둠)
    public static class IntegerScale {
        public const float BaseWidth = 640f;
        public const float BaseHeight = 360f;

        public static int Factor(int screenWidth, int screenHeight) {
            var fit = Math.Min(screenWidth / BaseWidth, screenHeight / BaseHeight);
            return Math.Max(1, (int)Math.Floor(fit));
        }
    }
}

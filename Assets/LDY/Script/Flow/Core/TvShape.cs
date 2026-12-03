using System;

namespace LDY.Flow.Core {
    public enum TvDirection {
        None,
        Closing, // 꺼지는 중(밝기 1 → 0)
        Opening // 켜지는 중(0 → 1)
    }

    // 브라운관이 꺼지고 켜지는 진행도. 1이 켜진 상태, 0이 완전히 꺼진 상태. 엔진을 모른다.
    // 한 값을 오르내리기만 하므로 켜지는 도중에 다시 꺼져도(켜지는 첫 0.25초 안에 사망 등) 지금 모양에서 이어서 꺼진다.
    public sealed class TvOpenness {
        public float Value { get; private set; } = 1f;
        public TvDirection Direction { get; private set; }

        public bool IsClosed => Value <= 0f;

        // 꺼지기 시작한 순간부터는 아직 값이 1이어도 켜진 상태로 치지 않는다.
        public bool IsOpen => Value >= 1f && Direction != TvDirection.Closing;

        public void Close() => Direction = IsClosed ? TvDirection.None : TvDirection.Closing;

        public void Open() => Direction = Value >= 1f ? TvDirection.None : TvDirection.Opening;

        // 연출 없이 완전히 꺼진 상태로(다른 연출이 화면을 가리는 동안 몰래 꺼 두고 곧 Open으로 켜기 위해)
        public void SnapClosed() {
            Value = 0f;
            Direction = TvDirection.None;
        }

        public void SnapOpen() {
            Value = 1f;
            Direction = TvDirection.None;
        }

        // 시간이 0 이하이면 그 방향은 한 번에 끝난다.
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

    // 화면에서 아직 보이는 창(정수 격자 좌표, 왼쪽 아래 기준). 창 바깥은 검은 막이 덮는다.
    public readonly struct TvWindow {
        public readonly bool Visible;
        public readonly int Left;
        public readonly int Right;
        public readonly int Bottom;
        public readonly int Top;

        // 줄이나 점으로 줄어든 구간: 밝은 흰색으로 칠한다(꺼지는 브라운관의 마지막 빛)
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

    // 진행도(openness) → 보이는 창의 모양.
    // 1 → LineSplit 구간: 가로는 그대로 두고 세로가 줄어 가로 한 줄이 된다.
    // LineSplit → 0 구간: 그 줄이 가운데 점으로 모인다. 0이면 아무것도 안 보인다. 켜질 때는 같은 길을 거꾸로 간다.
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

    // 640x360 기준 화면을 정수 배율로만 늘린다(일시정지 메뉴의 PauseScale과 같은 규칙. Flow는 Pause를 참조하지 않아 따로 둔다).
    public static class IntegerScale {
        public const float BaseWidth = 640f;
        public const float BaseHeight = 360f;

        public static int Factor(int screenWidth, int screenHeight) {
            var fit = Math.Min(screenWidth / BaseWidth, screenHeight / BaseHeight);
            return Math.Max(1, (int)Math.Floor(fit));
        }
    }
}

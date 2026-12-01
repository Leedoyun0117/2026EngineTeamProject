namespace LDY.CameraFollow.Core {
    public readonly struct Point2 {
        public Point2(float x, float y) {
            X = x;
            Y = y;
        }

        public float X { get; }
        public float Y { get; }

        public override string ToString() => $"({X:0.###}, {Y:0.###})";
    }

    public readonly struct ViewSize {
        public ViewSize(float halfWidth, float halfHeight) {
            HalfWidth = halfWidth;
            HalfHeight = halfHeight;
        }

        public float HalfWidth { get; }
        public float HalfHeight { get; }
        public float Height => HalfHeight * 2f;
    }

    // 맵 경계(월드 좌표). 카메라 중심이 아니라 화면이 이 안에 들어와야 한다.
    public readonly struct Area {
        public Area(float minX, float minY, float maxX, float maxY) {
            MinX = minX;
            MinY = minY;
            MaxX = maxX;
            MaxY = maxY;
        }

        public float MinX { get; }
        public float MinY { get; }
        public float MaxX { get; }
        public float MaxY { get; }
    }

    // 카메라 중심이 갈 수 있는 한 축의 범위. 맵이 화면보다 좁으면 Min == Max(가운데).
    public readonly struct AxisRange {
        public static readonly AxisRange Unbounded = new AxisRange(float.NegativeInfinity, float.PositiveInfinity);

        public AxisRange(float min, float max) {
            Min = min;
            Max = max;
        }

        public float Min { get; }
        public float Max { get; }

        public float Clamp(float value) => value < Min ? Min : value > Max ? Max : value;

        public static AxisRange ForCenter(float boundMin, float boundMax, float halfView) {
            var min = boundMin + halfView;
            var max = boundMax - halfView;
            if (min <= max)
                return new AxisRange(min, max);
            var mid = (boundMin + boundMax) * 0.5f;
            return new AxisRange(mid, mid);
        }
    }
}

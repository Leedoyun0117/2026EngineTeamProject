namespace LDY.CameraFollow.Core {
    // 거리 단위는 칸(1유닛), 시간 단위는 초.
    public readonly struct FollowTuning {
        public static readonly FollowTuning Default = new FollowTuning(
            deadZoneWidth: 4f, deadZoneHeight: 3f, horizontalSmoothTime: 0.35f, verticalSmoothTime: 0.5f,
            airborneEscape: 0.35f, edgeMargin: 1f, maxSpeed: 12f, snapDistance: 6f, pixelsPerUnit: 40);

        public FollowTuning(float deadZoneWidth, float deadZoneHeight, float horizontalSmoothTime,
            float verticalSmoothTime, float airborneEscape, float edgeMargin, float maxSpeed, float snapDistance,
            int pixelsPerUnit) {
            DeadZoneWidth = deadZoneWidth;
            DeadZoneHeight = deadZoneHeight;
            HorizontalSmoothTime = horizontalSmoothTime;
            VerticalSmoothTime = verticalSmoothTime;
            AirborneEscape = airborneEscape;
            EdgeMargin = edgeMargin;
            MaxSpeed = maxSpeed;
            SnapDistance = snapDistance;
            PixelsPerUnit = pixelsPerUnit;
        }

        public float DeadZoneWidth { get; }
        public float DeadZoneHeight { get; }
        public float HorizontalSmoothTime { get; }
        public float VerticalSmoothTime { get; }

        // 공중에서 데드존 위·아래로 화면 높이의 이 비율만큼 넘게 벗어나면 따라간다.
        public float AirborneEscape { get; }

        // 공중 추적 한계선이 화면 가장자리에서 최소 이만큼(칸) 안쪽에 있도록 줄인다.
        public float EdgeMargin { get; }
        public float MaxSpeed { get; }

        // 한 프레임에 플레이어가 이 거리(칸) 넘게 옮겨지면 순간이동으로 보고 즉시 맞춘다.
        public float SnapDistance { get; }

        // 0이면 픽셀 스냅을 하지 않는다.
        public int PixelsPerUnit { get; }

        public float HalfDeadZoneWidth => DeadZoneWidth * 0.5f;
        public float HalfDeadZoneHeight => DeadZoneHeight * 0.5f;
    }
}

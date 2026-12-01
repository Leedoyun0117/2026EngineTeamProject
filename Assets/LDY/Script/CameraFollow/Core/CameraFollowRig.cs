using System;

namespace LDY.CameraFollow.Core {
    // 초점(목표)과 부드럽게 따라가는 카메라 위치를 들고 있다. Output은 경계 제한과 픽셀 스냅까지 마친 최종 위치.
    public sealed class CameraFollowRig {
        private float _velocityX;
        private float _velocityY;

        public bool HasState { get; private set; }
        public Point2 Focus { get; private set; }
        public Point2 Position { get; private set; }
        public Point2 Output { get; private set; }
        public Point2 LastPlayer { get; private set; }

        public Point2 Snap(Point2 player, ViewSize view, Area? bounds, FollowTuning t) {
            var rangeX = RangeX(view, bounds);
            var rangeY = RangeY(view, bounds);
            Focus = new Point2(rangeX.Clamp(player.X), rangeY.Clamp(player.Y));
            Position = Focus;
            _velocityX = 0f;
            _velocityY = 0f;
            LastPlayer = player;
            HasState = true;
            return Output = Snapped(Position, t, rangeX, rangeY);
        }

        public Point2 Step(Point2 player, bool grounded, float dt, ViewSize view, Area? bounds, FollowTuning t) {
            if (!HasState || Distance(player, LastPlayer) > t.SnapDistance)
                return Snap(player, view, bounds, t);
            LastPlayer = player;
            if (dt <= 0f)
                return Output;

            var rangeX = RangeX(view, bounds);
            var rangeY = RangeY(view, bounds);
            Focus = new Point2(
                rangeX.Clamp(FocusRules.Horizontal(Focus.X, player.X, t)),
                rangeY.Clamp(FocusRules.Vertical(Focus.Y, player.Y, grounded, t, view)));

            var x = AxisSmoothing.SmoothDamp(Position.X, Focus.X, ref _velocityX, t.HorizontalSmoothTime, t.MaxSpeed, dt);
            var y = AxisSmoothing.SmoothDamp(Position.Y, Focus.Y, ref _velocityY, t.VerticalSmoothTime, t.MaxSpeed, dt);
            x = Tether(x, player.X, FocusRules.HorizontalLimit(t, view));
            y = Tether(y, player.Y, FocusRules.AirborneLimit(t, view));

            Position = new Point2(rangeX.Clamp(x), rangeY.Clamp(y));
            return Output = Snapped(Position, t, rangeX, rangeY);
        }

        // 부드럽게 따라가다 뒤처져도 플레이어가 한계선 밖으로 나가지는 않게 붙잡는다.
        private static float Tether(float camera, float player, float limit) {
            if (camera < player - limit)
                return player - limit;
            if (camera > player + limit)
                return player + limit;
            return camera;
        }

        private static Point2 Snapped(Point2 p, FollowTuning t, AxisRange rangeX, AxisRange rangeY) =>
            new Point2(AxisSmoothing.PixelSnap(p.X, t.PixelsPerUnit, rangeX),
                AxisSmoothing.PixelSnap(p.Y, t.PixelsPerUnit, rangeY));

        private static AxisRange RangeX(ViewSize view, Area? bounds) =>
            bounds is { } b ? AxisRange.ForCenter(b.MinX, b.MaxX, view.HalfWidth) : AxisRange.Unbounded;

        private static AxisRange RangeY(ViewSize view, Area? bounds) =>
            bounds is { } b ? AxisRange.ForCenter(b.MinY, b.MaxY, view.HalfHeight) : AxisRange.Unbounded;

        private static float Distance(Point2 a, Point2 b) {
            var dx = a.X - b.X;
            var dy = a.Y - b.Y;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }
    }
}

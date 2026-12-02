using LDY.CameraFollow.Core;
using NUnit.Framework;

namespace LDY.Tests.CameraFollow {
    public sealed class CameraFollowRigTests {
        private const float Dt = 1f / 60f;
        private static readonly FollowTuning T = FollowTuning.Default;
        private static readonly ViewSize View = new ViewSize(8f, 4.5f);
        private static readonly Area Map = new Area(0f, 0f, 60f, 30f);

        private static CameraFollowRig StartAt(float x, float y, Area? bounds = null) {
            var rig = new CameraFollowRig();
            rig.Snap(new Point2(x, y), View, bounds, T);
            return rig;
        }

        private static Point2 Run(CameraFollowRig rig, float x, float y, bool grounded, float seconds,
            Area? bounds = null) {
            var output = rig.Output;
            for (var t = 0f; t < seconds; t += Dt)
                output = rig.Step(new Point2(x, y), grounded, Dt, View, bounds, T);
            return output;
        }

        [Test]
        public void InsideDeadZone_CameraDoesNotMove() {
            var rig = StartAt(20f, 10f);
            var output = Run(rig, 21.9f, 11.4f, true, 2f);
            Assert.That(output.X, Is.EqualTo(20f));
            Assert.That(output.Y, Is.EqualTo(10f));
            Assert.That(rig.Focus.X, Is.EqualTo(20f));
        }

        [Test]
        public void OutsideDeadZone_FocusMovesOnlyUntilPlayerIsOnEdge() {
            var rig = StartAt(20f, 10f);
            Run(rig, 25f, 10f, true, 3f);
            Assert.That(rig.Focus.X, Is.EqualTo(25f - T.HalfDeadZoneWidth).Within(1e-4f));
            Assert.That(rig.Output.X, Is.EqualTo(23f).Within(1f / 40f));

            Run(rig, 19.5f, 10f, true, 3f);
            Assert.That(rig.Focus.X, Is.EqualTo(19.5f + T.HalfDeadZoneWidth).Within(1e-4f));
        }

        [Test]
        public void HorizontalFollow_IsSmoothNotInstant() {
            var rig = StartAt(20f, 10f);
            rig.Step(new Point2(25f, 10f), true, Dt, View, null, T);
            Assert.That(rig.Position.X, Is.GreaterThan(20f).And.LessThan(21f));
        }

        [Test]
        public void Airborne_VerticalStaysFixed_ThenFollowsAfterLanding() {
            var rig = StartAt(20f, 10f);
            var inAir = Run(rig, 20f, 12.8f, false, 1f);
            Assert.That(inAir.Y, Is.EqualTo(10f));
            Assert.That(rig.Focus.Y, Is.EqualTo(10f));

            var landed = Run(rig, 20f, 12.8f, true, 4f);
            Assert.That(rig.Focus.Y, Is.EqualTo(12.8f).Within(1e-4f));
            Assert.That(landed.Y, Is.EqualTo(12.8f).Within(1f / 40f));
        }

        [Test]
        public void Grounded_SmallStepInsideDeadZone_DoesNotMoveVertically() {
            var rig = StartAt(20f, 10f);
            Run(rig, 20f, 11f, true, 2f);
            Assert.That(rig.Focus.Y, Is.EqualTo(10f));
        }

        [Test]
        public void LongFall_FollowsWhileAirborne_AndKeepsPlayerOnScreen() {
            var rig = StartAt(20f, 25f);
            var y = 25f;
            var limit = FocusRules.AirborneLimit(T, View);
            for (var i = 0; i < 90; i++) {
                y -= 14f * Dt;
                var output = rig.Step(new Point2(20f, y), false, Dt, View, null, T);
                Assert.That(output.Y - y, Is.LessThanOrEqualTo(limit + 1f / 40f));
                Assert.That(output.Y - y, Is.LessThan(View.HalfHeight));
            }

            Assert.That(rig.Focus.Y, Is.LessThan(25f - 10f));
        }

        [Test]
        public void AirborneLimit_UsesEscapeFraction_CappedInsideScreen() {
            var wide = new ViewSize(20f, 20f);
            Assert.That(FocusRules.AirborneLimit(T, wide), Is.EqualTo(1.5f + 0.35f * 40f).Within(1e-4f));
            Assert.That(FocusRules.AirborneLimit(T, View), Is.EqualTo(View.HalfHeight - T.EdgeMargin).Within(1e-4f));
        }

        [Test]
        public void MapBounds_ClampCameraSoScreenStaysInside() {
            var rig = StartAt(3f, 3f, Map);
            Assert.That(rig.Output.X, Is.EqualTo(View.HalfWidth));
            Assert.That(rig.Output.Y, Is.EqualTo(View.HalfHeight));

            var output = Run(rig, 70f, 3f, true, 10f, Map);
            Assert.That(output.X, Is.EqualTo(Map.MaxX - View.HalfWidth));
        }

        [Test]
        public void MapSmallerThanView_CentersCamera() {
            var small = new Area(0f, 0f, 10f, 6f);
            var rig = StartAt(1f, 1f, small);
            Assert.That(rig.Output.X, Is.EqualTo(5f));
            Assert.That(rig.Output.Y, Is.EqualTo(3f));
        }

        [Test]
        public void Output_IsSnappedToPixelGrid() {
            var rig = StartAt(20.0123f, 10.0377f);
            AssertOnGrid(rig.Output);
            for (var i = 0; i < 40; i++) {
                rig.Step(new Point2(25.3f, 10f), true, Dt, View, null, T);
                AssertOnGrid(rig.Output);
            }
        }

        [Test]
        public void PixelSnap_NeverPushesOutsideBounds() {
            var range = new AxisRange(8.86f, 51.14f);
            Assert.That(AxisSmoothing.PixelSnap(8.86f, 40, range), Is.EqualTo(8.875f).Within(1e-5f));
            Assert.That(AxisSmoothing.PixelSnap(51.14f, 40, range), Is.EqualTo(51.125f).Within(1e-5f));
        }

        // 걷는 중 떨림 재현: 플레이어 그림은 1/40 스냅, 카메라는 플레이어보다 일정 간격(소수 px) 뒤에서 같은 속도로 따라간다.
        // 일반 스냅은 화면 속 간격이 n/n+1px로 프레임마다 바뀌고, FollowSnap은 한 값으로 고정된다.
        [Test]
        public void FollowSnap_KeepsScreenGapConstantWhileFollowing() {
            const int ppu = 40;
            const float lag = 2.3137f; // 칸, 92.548px
            var plain = new System.Collections.Generic.HashSet<int>();
            var follow = new System.Collections.Generic.HashSet<int>();
            for (var i = 0; i < 300; i++) {
                var player = 10f + i * (4f / 60f) + 0.0011f * i; // 소수 px 위치를 골고루 지나가게
                var camera = player - lag;
                var drawn = System.Math.Round((double)player * ppu);
                plain.Add((int)(drawn - System.Math.Round((double)AxisSmoothing.PixelSnap(camera, ppu, AxisRange.Unbounded) * ppu)));
                var snapped = AxisSmoothing.FollowSnap(camera, player, ppu, AxisRange.Unbounded);
                Assert.That((double)snapped * ppu, Is.EqualTo(System.Math.Round((double)snapped * ppu)).Within(1e-2), "격자 위");
                Assert.That(System.Math.Abs(snapped - camera), Is.LessThanOrEqualTo(1f / ppu + 1e-5f), "1px 안쪽");
                follow.Add((int)(drawn - System.Math.Round((double)snapped * ppu)));
            }

            Assert.That(plain.Count, Is.EqualTo(2), "일반 스냅은 간격이 두 값 사이를 오간다(떨림)");
            Assert.That(follow.Count, Is.EqualTo(1), "따라가기 스냅은 간격이 하나");
        }

        [Test]
        public void FollowSnap_FallsBackToPixelSnapOutsideRange() {
            var range = new AxisRange(8.86f, 51.14f);
            Assert.That(AxisSmoothing.FollowSnap(8.86f, 8.86f - 0.0249f, 40, range),
                Is.EqualTo(AxisSmoothing.PixelSnap(8.86f, 40, range)).Within(1e-5f));
            Assert.That(AxisSmoothing.FollowSnap(1f, 2f, 0, range), Is.EqualTo(1f));
        }

        [Test]
        public void MaxSpeed_LimitsCameraTravel() {
            var t = new FollowTuning(0f, 0f, 0.35f, 0.35f, 0.35f, 1f, 12f, 100f, 0);
            var view = new ViewSize(100f, 100f);
            var rig = new CameraFollowRig();
            rig.Snap(new Point2(0f, 0f), view, null, t);
            var previous = 0f;
            for (var i = 0; i < 120; i++) {
                var x = rig.Step(new Point2(50f, 0f), true, Dt, view, null, t).X;
                Assert.That((x - previous) / Dt, Is.LessThanOrEqualTo(12f + 1e-2f));
                previous = x;
            }

            Assert.That(previous, Is.GreaterThan(10f));
        }

        [Test]
        public void Teleport_SnapsImmediately() {
            var rig = StartAt(20f, 10f);
            var output = rig.Step(new Point2(45f, 22f), false, Dt, View, null, T);
            Assert.That(output.X, Is.EqualTo(45f));
            Assert.That(output.Y, Is.EqualTo(22f));
            Assert.That(rig.Focus.X, Is.EqualTo(45f));
        }

        [Test]
        public void Restart_SnapResetsToSpawnWithoutSmoothing() {
            var rig = StartAt(20f, 10f);
            Run(rig, 26f, 10f, true, 0.1f);
            var output = rig.Snap(new Point2(4.5f, 2f), View, Map, T);
            Assert.That(output.X, Is.EqualTo(View.HalfWidth));
            Assert.That(output.Y, Is.EqualTo(View.HalfHeight));
            var next = rig.Step(new Point2(4.5f, 2f), true, Dt, View, Map, T);
            Assert.That(next.X, Is.EqualTo(output.X));
            Assert.That(next.Y, Is.EqualTo(output.Y));
        }

        [Test]
        public void ZeroDeltaTime_KeepsOutput() {
            var rig = StartAt(20f, 10f);
            var output = rig.Step(new Point2(26f, 10f), true, 0f, View, null, T);
            Assert.That(output.X, Is.EqualTo(20f));
        }

        private static void AssertOnGrid(Point2 p) {
            Assert.That(p.X * 40f, Is.EqualTo(System.Math.Round(p.X * 40f)).Within(1e-3f));
            Assert.That(p.Y * 40f, Is.EqualTo(System.Math.Round(p.Y * 40f)).Within(1e-3f));
        }
    }
}

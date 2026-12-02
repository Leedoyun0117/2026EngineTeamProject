using System;
using LDY.Background.Core;
using NUnit.Framework;

namespace LDY.Tests.Background {
    public class WallpaperMathTests {
        private const float Eps = 1e-4f;
        private const float LargeEps = 1e-2f;
        private const float PatternTile = 6.4f; // 128px / PPU 40 × 배율 2
        private const float FloatTileW = 32f;   // 640px / 40 × 2
        private const float FloatTileH = 18f;   // 360px / 40 × 2

        [TestCase(0f, 10f, 6.4f)]
        [TestCase(0.7f, 10f, 7f)]
        [TestCase(0.95f, 10f, 9.5f)]
        [TestCase(1f, 10f, 10f)]
        [TestCase(0f, -10f, -12.8f)]
        [TestCase(0.7f, -10f, -13.4f)]
        [TestCase(0.95f, -10f, -15.9f)]
        [TestCase(1f, -10f, -10f)]
        [TestCase(0f, 0f, 0f)]
        [TestCase(0.7f, 0f, 0f)]
        public void WrapPosition_값(float p, float camera, float expected) {
            Assert.That(WallpaperMath.WrapPosition(camera, p, PatternTile), Is.EqualTo(expected).Within(Eps));
        }

        [TestCase(0f, 100000f)]
        [TestCase(0.7f, 100000f)]
        [TestCase(0.95f, 100000f)]
        [TestCase(1f, 100000f)]
        [TestCase(0f, -100000f)]
        [TestCase(0.7f, -54321.7f)]
        [TestCase(0.95f, -54321.7f)]
        [TestCase(0.7f, 12345.6f)]
        public void WrapPosition_큰값_음수에서도_규칙_유지(float p, float camera) {
            AssertWrapRules(camera, p, PatternTile, LargeEps);
            AssertWrapRules(camera, p, FloatTileW, LargeEps);
        }

        [TestCase(0f)]
        [TestCase(0.7f)]
        [TestCase(0.95f)]
        [TestCase(1f)]
        public void WrapPosition_작은값_구간_전체에서_규칙_유지(float p) {
            for (var camera = -50f; camera <= 50f; camera += 0.37f) {
                AssertWrapRules(camera, p, PatternTile, Eps);
                AssertWrapRules(camera, p, FloatTileH, Eps);
            }
        }

        [Test]
        public void WrapPosition_p0은_월드고정_p1은_화면고정() {
            for (var camera = -20f; camera <= 20f; camera += 1.3f) {
                var phase = Phase(WallpaperMath.WrapPosition(camera, 0f, PatternTile), PatternTile);
                Assert.That(Math.Min(phase, PatternTile - phase), Is.LessThan(Eps));
                Assert.That(WallpaperMath.WrapPosition(camera, 1f, PatternTile), Is.EqualTo(camera).Within(Eps));
            }
        }

        [Test]
        public void WrapPosition_타일크기_0이하는_예외() {
            Assert.Throws<ArgumentException>(() => WallpaperMath.WrapPosition(1f, 0.5f, 0f));
        }

        [TestCase(16f / 9f, PatternTile, PatternTile, 160f / 9f + 12.8f, 22.8f)]
        [TestCase(21f / 9f, PatternTile, PatternTile, 210f / 9f + 12.8f, 22.8f)]
        [TestCase(16f / 10f, PatternTile, PatternTile, 16f + 12.8f, 22.8f)]
        [TestCase(16f / 9f, FloatTileW, FloatTileH, 160f / 9f + 64f, 46f)]
        [TestCase(21f / 9f, FloatTileW, FloatTileH, 210f / 9f + 64f, 46f)]
        [TestCase(16f / 10f, FloatTileW, FloatTileH, 16f + 64f, 46f)]
        public void TiledSize_ortho5(float aspect, float tileW, float tileH, float width, float height) {
            var size = WallpaperMath.TiledSize(5f, aspect, tileW, tileH);
            Assert.That(size.Width, Is.EqualTo(width).Within(Eps));
            Assert.That(size.Height, Is.EqualTo(height).Within(Eps));
        }

        [Test]
        public void TiledSize_잘못된_입력은_예외() {
            Assert.Throws<ArgumentException>(() => WallpaperMath.TiledSize(0f, 1.7f, 1f, 1f));
            Assert.Throws<ArgumentException>(() => WallpaperMath.TiledSize(5f, 0f, 1f, 1f));
            Assert.Throws<ArgumentException>(() => WallpaperMath.TiledSize(5f, 1.7f, 0f, 1f));
        }

        [TestCase(16f / 9f)]
        [TestCase(21f / 9f)]
        [TestCase(16f / 10f)]
        public void 감기_후에도_화면을_항상_덮는다(float aspect) {
            const float ortho = 5f;
            var halfView = ortho * aspect;
            var size = WallpaperMath.TiledSize(ortho, aspect, PatternTile, PatternTile);
            for (var camera = -40f; camera <= 40f; camera += 0.53f)
            foreach (var p in new[] { 0f, 0.7f, 0.95f, 1f }) {
                var center = WallpaperMath.WrapPosition(camera, p, PatternTile);
                Assert.That(center - size.Width * 0.5f, Is.LessThanOrEqualTo(camera - halfView + Eps));
                Assert.That(center + size.Width * 0.5f, Is.GreaterThanOrEqualTo(camera + halfView - Eps));
            }
        }

        [TestCase(5f, 9f, 10f / 9f)]   // 640×360 띠(PPU 40 → 9칸)를 ortho 5 화면(10칸)에
        [TestCase(4.5f, 9f, 1f)]       // ortho 4.5면 1:1
        public void 세로_화면_고정_배율은_그림을_화면_높이에_맞춘다(float ortho, float spriteHeight, float expected) {
            var scale = WallpaperMath.FitScreenScale(ortho, spriteHeight);
            Assert.That(scale, Is.EqualTo(expected).Within(Eps));
            Assert.That(spriteHeight * scale, Is.EqualTo(ortho * 2f).Within(Eps));
        }

        [Test]
        public void 세로_화면_고정_배율은_잘못된_값을_거부한다() {
            Assert.Throws<ArgumentException>(() => WallpaperMath.FitScreenScale(0f, 9f));
            Assert.Throws<ArgumentException>(() => WallpaperMath.FitScreenScale(5f, 0f));
        }

        // 1) 층은 카메라보다 최대 1타일 뒤에 있다.  2) 무늬의 보이는 위상은 카메라 × p 와 같다.
        private static void AssertWrapRules(float camera, float p, float tile, float eps) {
            var position = WallpaperMath.WrapPosition(camera, p, tile);
            var lag = camera - position;
            Assert.That(lag, Is.GreaterThanOrEqualTo(-eps), $"cam={camera} p={p}");
            Assert.That(lag, Is.LessThan(tile + eps), $"cam={camera} p={p}");
            var phaseDiff = Phase(position - (double)camera * p, tile);
            Assert.That(Math.Min(phaseDiff, tile - phaseDiff), Is.LessThan(eps), $"cam={camera} p={p}");
        }

        private static float Phase(double value, float tile) => (float)(value - tile * Math.Floor(value / tile));
    }
}

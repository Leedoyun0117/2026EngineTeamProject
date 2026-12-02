using System;

namespace LDY.Background.Core {
    public readonly struct WallpaperExtent {
        public readonly float Width;
        public readonly float Height;

        public WallpaperExtent(float width, float height) {
            Width = width;
            Height = height;
        }
    }

    // 반복 무늬 바탕화면 계산. 한 축씩 다룬다.
    // p: 0 = 월드에 고정, 1 = 화면에 고정.
    public static class WallpaperMath {
        // 층은 카메라를 따라가되 타일 크기 단위로 감아서, 무늬가 카메라 이동의 p배만 움직이는 것처럼 보이게 한다.
        // 위치 = 카메라 - ((카메라 × (1 - p)) mod 타일)  (mod 결과는 항상 [0, 타일))
        public static float WrapPosition(float camera, float parallax, float tile) {
            if (tile <= 0f) throw new ArgumentException("타일 크기는 0보다 커야 한다");
            var p = Clamp01(parallax);
            var shift = PositiveMod(camera * (1.0 - p), tile);
            return (float)(camera - shift);
        }

        // Tiled 크기 = 화면 크기 + 타일 × 2. 감기로 생기는 최대 1타일 어긋남을 양쪽 모두 덮는다.
        public static WallpaperExtent TiledSize(float orthoSize, float aspect, float tileWidth, float tileHeight) {
            if (orthoSize <= 0f || aspect <= 0f) throw new ArgumentException("ortho 크기와 화면 비율은 0보다 커야 한다");
            if (tileWidth <= 0f || tileHeight <= 0f) throw new ArgumentException("타일 크기는 0보다 커야 한다");
            var viewHeight = orthoSize * 2.0;
            var viewWidth = viewHeight * aspect;
            return new WallpaperExtent((float)(viewWidth + tileWidth * 2.0), (float)(viewHeight + tileHeight * 2.0));
        }

        // 세로 화면 고정 층: 그림 한 장 높이를 화면 높이에 맞추는 세로 배율.
        // 위아래 그라데이션 띠처럼 세로로 반복하면 이음새가 보이는 그림에 쓴다.
        public static float FitScreenScale(float orthoSize, float spriteHeight) {
            if (orthoSize <= 0f) throw new ArgumentException("ortho 크기는 0보다 커야 한다");
            if (spriteHeight <= 0f) throw new ArgumentException("그림 높이는 0보다 커야 한다");
            return (float)(orthoSize * 2.0 / spriteHeight);
        }

        private static double PositiveMod(double value, double modulus) {
            var r = value - modulus * Math.Floor(value / modulus);
            return r >= modulus ? 0.0 : r;
        }

        private static double Clamp01(float value) => value < 0f ? 0.0 : value > 1f ? 1.0 : value;
    }
}

namespace LDY.Hive.Core {
    // 위치 표본으로 끝점 속도 계산. 줄 점이 픽셀 격자에 스냅돼 있어 프레임 속도가 떨리니 지수 이동 평균으로 평활화
    public sealed class SwingFilter {
        private readonly float _smoothing;
        private bool _hasLast;
        private float _lastX;
        private float _lastY;

        // 평균 시간(초). 작을수록 빠르지만 노이즈 큼
        public SwingFilter(float smoothing) {
            _smoothing = smoothing < 0.0001f ? 0.0001f : smoothing;
        }

        public float VelocityX { get; private set; }
        public float VelocityY { get; private set; }

        public float Speed => (float)System.Math.Sqrt(VelocityX * VelocityX + VelocityY * VelocityY);

        public void Step(float x, float y, float deltaTime) {
            if (deltaTime <= 0f)
                return;

            if (!_hasLast) {
                _hasLast = true;
                _lastX = x;
                _lastY = y;
                return;
            }

            var rawX = (x - _lastX) / deltaTime;
            var rawY = (y - _lastY) / deltaTime;
            var alpha = 1f - (float)System.Math.Exp(-deltaTime / _smoothing);
            VelocityX += (rawX - VelocityX) * alpha;
            VelocityY += (rawY - VelocityY) * alpha;
            _lastX = x;
            _lastY = y;
        }
    }

    // 수직 아래 0도, 도 단위. 줄 시작점 → 끝점 방향
    public static class RopeAngle {
        public static float Degrees(float anchorX, float anchorY, float tipX, float tipY) {
            var dx = tipX - anchorX;
            var dy = anchorY - tipY;
            if (dx * dx + dy * dy < 0.000001f)
                return 0f;

            return (float)(System.Math.Atan2(dx, dy) * 180.0 / System.Math.PI);
        }
    }

}

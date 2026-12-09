namespace LDY.Audio.Core {
    // 걷는 동안 일정 간격으로 발소리 신호. 멈추면 리셋돼서 다음 걸음은 즉시 한 번 울림
    public sealed class FootstepTimer {
        private float _since;
        private bool _walking;

        public bool Tick(float dt, bool walking, float interval) {
            if (!walking || interval <= 0f) {
                _walking = false;
                return false;
            }

            if (!_walking) {
                _walking = true;
                _since = 0f;
                return true;
            }

            _since += dt;
            if (_since < interval)
                return false;

            _since -= interval;
            return true;
        }
    }
}

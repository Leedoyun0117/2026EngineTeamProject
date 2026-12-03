namespace LDY.Audio.Core {
    // 걷는 동안 일정 간격으로 발소리 신호를 내는 순수 타이머. 멈추면 초기화돼 다음 걸음은 바로 한 번 울린다.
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

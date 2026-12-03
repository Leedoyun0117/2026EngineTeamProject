using System;

namespace LDY.FloorDark {
    // 층별 어둠의 상태 하나. 입력은 (현재 층, 밝기 능력 보유)와 unscaled 시간뿐이고,
    // 출력은 층마다 알파다. 입력에서 매번 새로 계산하므로 능력 교체·사망·재시작·Alt 뒤에도 어긋나지 않는다.
    public sealed class FloorDarkModel {
        private readonly FloorDarkSettings _settings;
        private readonly FloorFadeTracker _fade;
        private readonly bool[] _lit;
        private bool _primed;

        public FloorDarkModel(int floorCount, FloorDarkSettings settings) {
            _settings = settings ?? new FloorDarkSettings();
            var count = floorCount < 0 ? 0 : floorCount;
            _fade = new FloorFadeTracker(count);
            _lit = new bool[count];
        }

        public int FloorCount => _lit.Length;

        public float Alpha(int floor) => _fade.Alpha(floor);
        public bool IsLit(int floor) => floor >= 0 && floor < _lit.Length && _lit[floor];
        public bool IsSettled => _fade.AllSettled;

        // 첫 평가는 페이드 없이 곧바로 맞춘다(씬이 시작될 때 어긋난 상태에서 천천히 오지 않도록).
        public void Evaluate(int currentFloor, bool holdsLight) {
            FloorDarkRules.Resolve(_lit.Length, currentFloor, holdsLight, _lit);
            for (var i = 0; i < _lit.Length; i++)
                _fade.SetTarget(i, _settings.TargetAlpha(_lit[i]));

            if (_primed) return;
            _fade.Snap();
            _primed = true;
        }

        // 다음 Evaluate를 첫 평가처럼 취급한다(컴포넌트가 다시 켜질 때).
        public void Reprime() => _primed = false;

        // 값이 바뀐 층이 있으면 true.
        public bool Tick(float unscaledDelta) {
            var swing = Math.Abs(_settings.SafeDarkAlpha - _settings.SafeLitAlpha);
            return _fade.Step(unscaledDelta, swing, _settings.SafeFadeSeconds);
        }
    }
}

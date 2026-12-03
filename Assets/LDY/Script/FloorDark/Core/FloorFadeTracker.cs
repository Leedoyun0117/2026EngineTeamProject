using System;

namespace LDY.FloorDark {
    // 층마다 알파를 목표값으로 일정한 속도로 옮긴다. 시간은 호출하는 쪽이 unscaled 델타를 넘긴다.
    // 속도 = |어둠 - 밝음| / fadeSeconds 라서, 완전히 오가면 fadeSeconds가 걸리고 중간에 방향이 바뀌어도 이어서 움직인다.
    public sealed class FloorFadeTracker {
        private readonly float[] _alpha;
        private readonly float[] _target;

        public FloorFadeTracker(int floorCount) {
            var count = floorCount < 0 ? 0 : floorCount;
            _alpha = new float[count];
            _target = new float[count];
        }

        public int Count => _alpha.Length;

        public float Alpha(int floor) => InRange(floor) ? _alpha[floor] : 0f;
        public float Target(int floor) => InRange(floor) ? _target[floor] : 0f;
        public bool IsSettled(int floor) => !InRange(floor) || _alpha[floor] == _target[floor];

        public bool AllSettled {
            get {
                for (var i = 0; i < _alpha.Length; i++)
                    if (_alpha[i] != _target[i]) return false;
                return true;
            }
        }

        public void SetTarget(int floor, float alpha) {
            if (InRange(floor)) _target[floor] = float.IsNaN(alpha) ? 0f : alpha;
        }

        // 지금 알파를 목표에 바로 맞춘다(첫 평가, 씬 시작, 컨트롤러가 다시 켜질 때).
        public void Snap() => Array.Copy(_target, _alpha, _alpha.Length);

        // swing: 알파 한 번 왕복(어둠<->밝음)의 크기. fullSwingSeconds 이하이면 즉시 맞춘다.
        // 값이 바뀐 층이 있으면 true.
        public bool Step(float unscaledDelta, float swing, float fullSwingSeconds) {
            var changed = false;
            var instant = !(fullSwingSeconds > 0f) || !(swing > 0f);
            var step = instant || !(unscaledDelta > 0f) ? 0f : swing / fullSwingSeconds * unscaledDelta;

            for (var i = 0; i < _alpha.Length; i++) {
                var from = _alpha[i];
                if (from == _target[i]) continue;

                float next;
                if (instant) {
                    next = _target[i];
                } else {
                    var diff = _target[i] - from;
                    next = diff > 0f ? Math.Min(from + step, _target[i]) : Math.Max(from - step, _target[i]);
                }

                if (next != from) {
                    _alpha[i] = next;
                    changed = true;
                }
            }

            return changed;
        }

        private bool InRange(int floor) => floor >= 0 && floor < _alpha.Length;
    }
}

using System.Collections.Generic;

namespace LDY.Audio.Core {
    // 같은 키가 너무 자주 겹치지 않게 막는 순수 로직. 시간은 호출하는 쪽이 넘긴 값(초)으로만 흐른다.
    public sealed class PlaybackGate {
        private readonly Dictionary<int, float> _lastStart = new Dictionary<int, float>();
        private readonly Dictionary<int, List<float>> _endTimes = new Dictionary<int, List<float>>();

        // 허용되면 기록하고 true. minInterval은 같은 키의 시작 사이 최소 간격, maxVoices는 동시에 울리는 수 상한(0 이하면 제한 없음).
        public bool TryPlay(int key, float now, float duration, float minInterval, int maxVoices) {
            if (minInterval > 0f && _lastStart.TryGetValue(key, out var last) && now - last < minInterval)
                return false;

            if (!_endTimes.TryGetValue(key, out var ends)) {
                ends = new List<float>();
                _endTimes[key] = ends;
            }

            ends.RemoveAll(end => end <= now);
            if (maxVoices > 0 && ends.Count >= maxVoices)
                return false;

            _lastStart[key] = now;
            ends.Add(now + (duration > 0f ? duration : 0f));
            return true;
        }

        public int Active(int key, float now) {
            if (!_endTimes.TryGetValue(key, out var ends))
                return 0;

            var count = 0;
            foreach (var end in ends)
                if (end > now)
                    count++;
            return count;
        }

        public void Clear() {
            _lastStart.Clear();
            _endTimes.Clear();
        }
    }
}

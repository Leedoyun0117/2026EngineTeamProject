using System.Collections.Generic;

namespace LDY.Audio.Core {
    // 같은 키 과다 중첩 방지. 시간은 호출부가 넘긴 값(초)으로만 진행
    public sealed class PlaybackGate {
        private readonly Dictionary<int, float> _lastStart = new Dictionary<int, float>();
        private readonly Dictionary<int, List<float>> _endTimes = new Dictionary<int, List<float>>();

        // 허용 시 기록 후 true. minInterval = 같은 키 시작 간 최소 간격, maxVoices = 동시 재생 상한(0 이하면 무제한)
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

using UnityEngine;

namespace LDY.Flow {
    // 현재 스테이지 id + 이번 시도 경과 시간(일시정지 제외, scaled)
    public sealed class StageSession {
        private float _startedAt;

        public string StageId { get; private set; }
        public bool IsActive => !string.IsNullOrEmpty(StageId);
        public float Elapsed => IsActive ? Time.time - _startedAt : 0f;

        public void Begin(string stageId) {
            StageId = stageId;
            _startedAt = Time.time;
        }

        public void End() => StageId = null;
    }
}

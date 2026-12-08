using System.Collections.Generic;

namespace LDY.Script {
    // 실제 정지/해제 담당(구현 방식 숨김)
    public interface ISuspendSink {
        void SetSuspended(bool suspended);
    }

    // 여러 곳(줄, Alt)의 요청을 합산. 하나라도 남아 있으면 정지 유지
    public sealed class SuspendRequestHub {
        private readonly HashSet<object> _owners = new();
        private readonly ISuspendSink _sink;

        public SuspendRequestHub(ISuspendSink sink) {
            _sink = sink;
        }

        public bool IsSuspended => _owners.Count > 0;

        // 0→1일 때만 실제 정지
        public void Request(object owner) {
            if (owner == null || !_owners.Add(owner))
                return;

            if (_owners.Count == 1)
                _sink.SetSuspended(true);
        }

        // 1→0일 때만 실제 해제
        public void Release(object owner) {
            if (owner == null || !_owners.Remove(owner))
                return;

            if (_owners.Count == 0)
                _sink.SetSuspended(false);
        }
    }
}

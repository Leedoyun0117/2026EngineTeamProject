using System.Collections.Generic;

namespace LDY.Hud.Core {
    public enum StopCueEventKind {
        Stopped,
        Released,
        // 대상이 사라졌다. 풀림 연출 없이 정리만.
        Dropped
    }

    public readonly struct StopCueEvent {
        public StopCueEvent(int id, StopCueEventKind kind) {
            Id = id;
            Kind = kind;
        }

        public int Id { get; }
        public StopCueEventKind Kind { get; }
    }

    // StopObjSkill_HTY의 현재 멈춤 대상(_stopObj)이 바뀌는 순간으로 멈춤/풀림을 알아낸다. 멈춤은 한 번에 하나(기획서).
    //  - 없음 → X: X 멈춤
    //  - X → 없음: X 풀림 (같은 대상 재사용, 화면 이탈, 능력 해제)
    //  - X → Y: X 풀림, Y 멈춤 (새 대상을 고정하면 이전 대상은 바로 풀린다)
    // id 0은 대상 없음.
    public sealed class StopCueTracker {
        private int _current;

        public int Current => _current;

        public bool IsActive(int id) => id != 0 && id == _current;

        public void Update(int currentId, List<StopCueEvent> events) {
            if (currentId == _current)
                return;

            var previous = _current;
            _current = currentId;
            if (previous != 0)
                events.Add(new StopCueEvent(previous, StopCueEventKind.Released));
            if (currentId != 0)
                events.Add(new StopCueEvent(currentId, StopCueEventKind.Stopped));
        }

        public void Drop(int id, List<StopCueEvent> events) {
            if (id == 0 || id != _current)
                return;

            _current = 0;
            events.Add(new StopCueEvent(id, StopCueEventKind.Dropped));
        }

        public void Clear() => _current = 0;
    }
}

using System;

namespace LDY.Spider {
    // 월드 좌표 사각형. 플레이어가 안에 있으면 공격
    public readonly struct AttackZone {
        public readonly float MinX;
        public readonly float MaxX;
        public readonly float MinY;
        public readonly float MaxY;

        public AttackZone(float minX, float minY, float maxX, float maxY) {
            MinX = Math.Min(minX, maxX);
            MaxX = Math.Max(minX, maxX);
            MinY = Math.Min(minY, maxY);
            MaxY = Math.Max(minY, maxY);
        }

        public bool Contains(float x, float y) => x >= MinX && x <= MaxX && y >= MinY && y <= MaxY;
    }

    // 두 마디 합이 length, 소켓이 바닥보다 drop만큼 높음
    public static class ReachGeometry {
        // margin은 완전히 펴진 끝을 피하는 여유. drop ≥ length면 못 닿아서 -1
        public static float Horizontal(float length, float drop, float margin) {
            if (drop >= length)
                return -1f;

            var squared = length * length - drop * drop;
            return Math.Max(0f, MathF.Sqrt(squared) - margin);
        }
    }

    // 도망 완료·곰덫 몸 접촉 어느 경로로 와도 onDefeated 1회
    public sealed class DefeatLatch {
        public bool Raised { get; private set; }

        public bool TryRaise() {
            if (Raised)
                return false;

            Raised = true;
            return true;
        }
    }

    // 처치 전 켜짐, 처치 후 꺼짐(재점등 없음)
    public sealed class BlockWallGate {
        public bool Blocking { get; private set; } = true;

        public void OnDefeated() => Blocking = false;
    }
}

namespace LDY.Spider {
    // 예고 볼 시간 확보용. 구역 벗어나면 다시 셈
    public sealed class ZoneEntryGate {
        private readonly float _delay;
        private readonly float _exitGrace;
        private float _inside;
        private float _outside;

        public ZoneEntryGate(float delay, float exitGrace = 0f) {
            _delay = delay;
            _exitGrace = exitGrace;
        }

        public bool Ready => _inside >= _delay && _inside > 0f;

        public bool Step(bool inZone, float deltaTime) {
            // 경계에서 잠깐 벗어났다 돌아오는 것(발 y가 밑변에 걸치는 등)은 안에 있던 걸로 처리
            if (inZone) {
                _outside = 0f;
                _inside += deltaTime;
            }
            else {
                _outside += deltaTime;
                if (_outside > _exitGrace)
                    _inside = 0f;
            }

            return _inside >= _delay && _inside > 0f;
        }
    }
}

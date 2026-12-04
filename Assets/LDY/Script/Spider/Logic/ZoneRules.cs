using System;

namespace LDY.Spider {
    // 거미가 공격하는 구역(월드 좌표 사각형). 플레이어가 안에 있으면 공격한다.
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

    // 다리가 소켓에서 바닥까지 닿을 수 있는 가로 거리. 두 마디 합이 length, 소켓이 바닥보다 drop만큼 높다.
    public static class ReachGeometry {
        // 바닥에 닿는 가장 먼 가로 거리. margin은 완전히 펴진 끝을 피하는 여유. drop이 length 이상이면 바닥에 못 닿아 -1.
        public static float Horizontal(float length, float drop, float margin) {
            if (drop >= length)
                return -1f;

            var squared = length * length - drop * drop;
            return Math.Max(0f, MathF.Sqrt(squared) - margin);
        }
    }

    // onDefeated가 어떤 경로(도망 완료, 곰덫 몸 접촉)로 와도 한 번만 나가게 한다.
    public sealed class DefeatLatch {
        public bool Raised { get; private set; }

        public bool TryRaise() {
            if (Raised)
                return false;

            Raised = true;
            return true;
        }
    }

    // 거미 뒤로 못 가게 하는 보이지 않는 벽의 켜짐 상태. 처치되기 전에는 켜져 있고, 처치되면 꺼진다(다시 켜지지 않는다).
    public sealed class BlockWallGate {
        public bool Blocking { get; private set; } = true;

        public void OnDefeated() => Blocking = false;
    }
}

namespace LDY.Spider {
    // 공격 구역에 처음 들어온 뒤 delay초가 지나야 공격을 시작하게 한다(예고를 볼 시간). 구역을 벗어나면 다시 센다.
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
            // 경계에서 잠깐 벗어났다 돌아오는 것(발 y가 구역 밑변에 걸치는 등)은 안에 있던 것으로 본다.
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

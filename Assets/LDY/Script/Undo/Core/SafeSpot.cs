using System;

namespace LDY.Rewind {
    // 위치 복귀 수치·조건 모음. 조정은 여기 값만
    public sealed class RewindTuning {
        public float SampleInterval = 0.1f;   // 안전 위치를 기록하는 간격(초)
        public float HistorySeconds = 10f;    // 링 버퍼가 기억하는 길이(초)
        public float MinAge = 1.5f; // 방금 위치로 돌아가는 것 방지
        public float MaxAge = 3f;
        public float MinDistance = 1.5f;
        public float Cooldown = 0.5f;         // Z 위치 복귀 사이 최소 간격(초)
        public float GroundProbe = 0.2f;      // 발밑 검사 거리
        public float OverlapShrink = 0.1f; // 접촉만으로는 겹침이 안 되게 줄임
        public float HazardMargin = 0.4f;

        // 끌 수 있는 기록 조건
        public bool RequireGrounded = true;
        public bool RejectOverlap = true;
        public bool RejectMovingGround = true; // MovingTags 태그 또는 Kinematic 몸(움직이는 발판·피스톤) 위
        public bool RejectDynamicGround = true;   // 밀리는 상자 위
        public bool RejectHazard = true;

        public string[] MovingTags = { "MovingBlock" };
        public string[] HazardLayers = { "Spike" };
        public string[] HazardTypeNames = { "KillHitbox", "MouseTrap", "NeedleKiller", "StageDeathZone", "PistonCrush" };

        public int Capacity => (int)Math.Ceiling(HistorySeconds / Math.Max(0.01f, SampleInterval)) + 2;

        public static RewindTuning Default => new RewindTuning();
    }

    // 런타임이 채움
    public readonly struct SpotFacts {
        public SpotFacts(bool grounded, bool overlapping, bool onMovingGround, bool onDynamicGround, bool onHazard,
            bool altActive, bool dying, bool inputLocked, bool frozen, bool hanging) {
            Grounded = grounded;
            Overlapping = overlapping;
            OnMovingGround = onMovingGround;
            OnDynamicGround = onDynamicGround;
            OnHazard = onHazard;
            AltActive = altActive;
            Dying = dying;
            InputLocked = inputLocked;
            Frozen = frozen;
            Hanging = hanging;
        }

        public bool Grounded { get; }
        public bool Overlapping { get; }
        public bool OnMovingGround { get; }
        public bool OnDynamicGround { get; }
        public bool OnHazard { get; }
        public bool AltActive { get; }
        public bool Dying { get; }
        public bool InputLocked { get; }
        public bool Frozen { get; }
        public bool Hanging { get; }
    }

    public static class SafeSpotRules {
        public static bool CanRecord(RewindTuning t, SpotFacts f) {
            if (f.AltActive || f.Dying || f.InputLocked || f.Frozen || f.Hanging) return false;
            if (t.RequireGrounded && !f.Grounded) return false;
            if (t.RejectOverlap && f.Overlapping) return false;
            if (t.RejectMovingGround && f.OnMovingGround) return false;
            if (t.RejectDynamicGround && f.OnDynamicGround) return false;
            if (t.RejectHazard && f.OnHazard) return false;
            return true;
        }
    }

    public readonly struct SafeSpot {
        public SafeSpot(float time, float x, float y) {
            Time = time;
            X = x;
            Y = y;
        }

        public float Time { get; }
        public float X { get; }
        public float Y { get; }
    }

    // 가득 차면 가장 오래된 것 덮어씀. Get(0)이 최신
    public sealed class SafeSpotBuffer {
        private readonly SafeSpot[] _items;
        private int _head;
        private int _count;

        public SafeSpotBuffer(int capacity) {
            _items = new SafeSpot[Math.Max(1, capacity)];
        }

        public int Count => _count;
        public int Capacity => _items.Length;

        public void Add(SafeSpot spot) {
            _items[_head] = spot;
            _head = (_head + 1) % _items.Length;
            if (_count < _items.Length) _count++;
        }

        public SafeSpot Get(int fromNewest) {
            if (fromNewest < 0 || fromNewest >= _count) throw new ArgumentOutOfRangeException(nameof(fromNewest));
            var index = (_head - 1 - fromNewest + _items.Length * 2) % _items.Length;
            return _items[index];
        }

        public void Clear() {
            _head = 0;
            _count = 0;
        }

        // 도착 지점 하나만 남김(연타로 계속 과거로 거슬러 가기 방지)
        public void ResetTo(SafeSpot spot) {
            Clear();
            Add(spot);
        }
    }

    public sealed class SafeSpotSampler {
        private float _last = float.NegativeInfinity;

        public bool Due(float now, float interval) => now - _last >= interval || now < _last;

        public void Mark(float now) => _last = now;

        public void Reset() => _last = float.NegativeInfinity;
    }

    public sealed class RewindCooldown {
        private float _readyAt = float.NegativeInfinity;

        public bool Ready(float now) => now >= _readyAt;

        public void Use(float now, float seconds) => _readyAt = now + seconds;

        public void Reset() => _readyAt = float.NegativeInfinity;
    }

    public enum PickResult {
        Found,
        NoHistory, // 시간 창(MinAge~MaxAge) 안 기록 없음
        TooClose, // 창 안 기록이 전부 현재 위치와 너무 가까움
        Blocked // 후보는 있었지만 전부 도착 지점이 막힘
    }

    public static class SafeSpotSelector {
        // 최신부터 탐색, 시간 창 안 + 충분히 멂 + 도착 지점 비어 있음인 첫 항목
        public static PickResult Pick(SafeSpotBuffer buffer, float now, float curX, float curY, RewindTuning t,
            Func<SafeSpot, bool> isFree, out SafeSpot chosen) {
            chosen = default;
            var inWindow = false;
            var farEnough = false;
            for (var i = 0; i < buffer.Count; i++) {
                var spot = buffer.Get(i);
                var age = now - spot.Time;
                if (age < t.MinAge) continue;
                if (age > t.MaxAge) break;

                inWindow = true;
                var dx = spot.X - curX;
                var dy = spot.Y - curY;
                if (dx * dx + dy * dy < t.MinDistance * t.MinDistance) continue;

                farEnough = true;
                if (isFree != null && !isFree(spot)) continue;

                chosen = spot;
                return PickResult.Found;
            }

            if (!inWindow) return PickResult.NoHistory;
            return farEnough ? PickResult.Blocked : PickResult.TooClose;
        }
    }

    public enum RewindBlock {
        None,
        NoPlayer,
        Menu,
        Busy,
        InputLocked,
        Dying,
        Frozen
    }

    public readonly struct RewindContext {
        public RewindContext(bool hasPlayer, bool menuOpen, bool busy, bool inputLocked, bool dying, bool frozen) {
            HasPlayer = hasPlayer;
            MenuOpen = menuOpen;
            Busy = busy;
            InputLocked = inputLocked;
            Dying = dying;
            Frozen = frozen;
        }

        public bool HasPlayer { get; }
        public bool MenuOpen { get; }
        public bool Busy { get; }
        public bool InputLocked { get; }
        public bool Dying { get; }
        public bool Frozen { get; }
    }

    public readonly struct RewindFeedback {
        public RewindFeedback(bool sound, string toast) {
            Sound = sound;
            Toast = toast;
        }

        public bool Sound { get; }
        public string Toast { get; }
    }

    public static class RewindGate {
        public static RewindBlock Evaluate(RewindContext c) {
            if (!c.HasPlayer) return RewindBlock.NoPlayer;
            if (c.MenuOpen) return RewindBlock.Menu;
            if (c.Busy) return RewindBlock.Busy;
            if (c.Dying) return RewindBlock.Dying;
            if (c.InputLocked) return RewindBlock.InputLocked;
            if (c.Frozen) return RewindBlock.Frozen;
            return RewindBlock.None;
        }

        // 플레이어 없음(타이틀 등)·ESC 메뉴·전환 연출 중엔 무음
        public static RewindFeedback FeedbackFor(RewindBlock block) {
            switch (block) {
                case RewindBlock.Dying: return new RewindFeedback(true, null);
                case RewindBlock.InputLocked: return new RewindFeedback(true, "지금은 조작할 수 없다");
                case RewindBlock.Frozen: return new RewindFeedback(true, "정지 중에는 되돌릴 수 없다");
                default: return new RewindFeedback(false, null);
            }
        }

        public static string MessageFor(PickResult result) {
            switch (result) {
                case PickResult.NoHistory: return "돌아갈 안전한 위치가 없다";
                case PickResult.TooClose: return "이전 위치와 너무 가깝다";
                case PickResult.Blocked: return "돌아갈 위치가 막혀 있다";
                default: return string.Empty;
            }
        }
    }
}

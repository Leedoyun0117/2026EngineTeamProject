using System;
using System.Collections.Generic;

namespace LDY.Hud.Core {
    public enum AcquireKind {
        None,
        New,
        Duplicate
    }

    public readonly struct AcquireEvent {
        public AcquireEvent(AbilitySlotState slot, AcquireKind kind, bool hasOrigin, float originX, float originY) {
            Slot = slot;
            Kind = kind;
            HasOrigin = hasOrigin;
            OriginX = originX;
            OriginY = originY;
        }

        public AbilitySlotState Slot { get; }
        public AcquireKind Kind { get; }
        public bool HasOrigin { get; }
        public float OriginX { get; }
        public float OriginY { get; }
    }

    // 능력이 바뀌었으면 새 획득. 바뀌지 않았는데 흡수 대상이 사라졌고 그 능력을 이미 들고 있으면 중복 흡수.
    public static class AcquireJudge {
        public static AcquireKind Judge(bool skillChanged, AbilitySlotState held, bool providerConsumed, AbilityId providerAbility) {
            if (skillChanged)
                return held.HasAbility ? AcquireKind.New : AcquireKind.None;
            if (providerConsumed && held.IsMapped && held.Id == providerAbility)
                return AcquireKind.Duplicate;
            return AcquireKind.None;
        }
    }

    public enum AcquireStep {
        HitStop,
        Fly,
        SlotFlash,
        Banner,
        Done
    }

    public readonly struct AcquireTimings {
        public AcquireTimings(float hitStopSeconds, float flySeconds, int flashFrames, int bounceFrames, float bannerSeconds) {
            HitStopSeconds = hitStopSeconds;
            FlySeconds = flySeconds;
            FlashFrames = flashFrames;
            BounceFrames = bounceFrames;
            BannerSeconds = bannerSeconds;
        }

        public float HitStopSeconds { get; }
        public float FlySeconds { get; }
        public int FlashFrames { get; }
        public int BounceFrames { get; }
        public float BannerSeconds { get; }
        public int SlotFrames => Math.Max(FlashFrames, BounceFrames);
    }

    // 획득 연출 순서. 새 능력: 히트스톱 → 아이콘 비행 → 칸 강조 → 배너. 중복: 칸 강조만.
    // 칸 강조는 프레임 수로, 나머지는 초로 끝난다. 길이가 0인 단계는 건너뛴다.
    public sealed class AcquireSequence {
        private static readonly AcquireStep[] NewSteps = { AcquireStep.HitStop, AcquireStep.Fly, AcquireStep.SlotFlash, AcquireStep.Banner };
        private static readonly AcquireStep[] DuplicateSteps = { AcquireStep.SlotFlash };

        private readonly AcquireTimings _timings;
        private readonly AcquireStep[] _steps;
        private int _index;
        private float _elapsed;

        public AcquireSequence(AcquireTimings timings, AcquireKind kind) {
            _timings = timings;
            _steps = kind == AcquireKind.Duplicate ? DuplicateSteps : kind == AcquireKind.New ? NewSteps : Array.Empty<AcquireStep>();
            SkipEmpty();
        }

        public IReadOnlyList<AcquireStep> Steps => _steps;
        public AcquireStep Current => _index < _steps.Length ? _steps[_index] : AcquireStep.Done;
        public bool IsDone => Current == AcquireStep.Done;
        public int FrameInStep { get; private set; }

        public float Progress {
            get {
                var length = Length(Current);
                return length <= 0f ? 1f : Math.Min(1f, _elapsed / length);
            }
        }

        // 단계가 바뀌었으면 true.
        public bool Tick(float deltaTime) {
            if (IsDone)
                return false;

            _elapsed += Math.Max(0f, deltaTime);
            FrameInStep++;
            if (!Finished())
                return false;

            Advance();
            return true;
        }

        private bool Finished() {
            switch (Current) {
                case AcquireStep.SlotFlash: return FrameInStep >= _timings.SlotFrames;
                default: return _elapsed >= Length(Current);
            }
        }

        private float Length(AcquireStep step) {
            switch (step) {
                case AcquireStep.HitStop: return _timings.HitStopSeconds;
                case AcquireStep.Fly: return _timings.FlySeconds;
                case AcquireStep.Banner: return _timings.BannerSeconds;
                default: return 0f;
            }
        }

        private bool IsEmpty(AcquireStep step) =>
            step == AcquireStep.SlotFlash ? _timings.SlotFrames <= 0 : Length(step) <= 0f;

        private void Advance() {
            _index++;
            SkipEmpty();
        }

        private void SkipEmpty() {
            _elapsed = 0f;
            FrameInStep = 0;
            while (_index < _steps.Length && IsEmpty(_steps[_index]))
                _index++;
        }
    }

    public readonly struct HudPoint {
        public HudPoint(float x, float y) {
            X = x;
            Y = y;
        }

        public float X { get; }
        public float Y { get; }
    }

    // 원래 위치 → 플레이어 → HUD 칸을 거리 비율로 지나는 꺾은선. 정수 픽셀에 맞추고, 크기는 앞 절반 2배·뒤 절반 1배.
    public static class FlightPath {
        public static HudPoint At(float t, HudPoint from, HudPoint via, HudPoint to) {
            t = Math.Max(0f, Math.Min(1f, t));
            var first = Distance(from, via);
            var second = Distance(via, to);
            var total = first + second;
            if (total <= 0f)
                return Snap(to);

            var travelled = t * total;
            var point = travelled <= first
                ? Lerp(from, via, first > 0f ? travelled / first : 1f)
                : Lerp(via, to, second > 0f ? (travelled - first) / second : 1f);
            return Snap(point);
        }

        public static int ScaleAt(float t) => t < 0.5f ? 2 : 1;

        private static float Distance(HudPoint a, HudPoint b) {
            var dx = b.X - a.X;
            var dy = b.Y - a.Y;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        private static HudPoint Lerp(HudPoint a, HudPoint b, float t) =>
            new HudPoint(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);

        private static HudPoint Snap(HudPoint p) => new HudPoint(PixelSnap.Snap(p.X), PixelSnap.Snap(p.Y));
    }
}

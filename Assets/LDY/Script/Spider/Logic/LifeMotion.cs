using System;

namespace LDY.Spider {
    // 제자리 고정 거미의 "살아 있는 느낌" 수치. 값은 SpiderSettings에서 온다.
    public struct LifeTuning {
        public float SwayAmplitudeX;   // 좌우 흔들림 진폭
        public float SwayPeriodX;
        public float BreathAmplitudeY; // 위아래 숨쉬기 진폭
        public float BreathPeriodY;
        public float MaxOffset;        // 흔들림+숨쉬기+웅크림 합이 고정점에서 벗어날 수 있는 한계
        public float ToeLiftHeight;    // 쉬는 동안 발끝을 드는 높이
        public float ToeLiftPeriod;    // 한 다리가 발끝을 드는 간격(다리마다 박자가 다르다)
        public float ToePeriodSpread;  // 다리마다 간격에 더해지는 차이
        public float ToeLiftDuration;  // 한 번 들었다 놓는 시간
        public float RestepMin;        // 가끔 발 위치를 옮기는 간격 범위(초)
        public float RestepMax;
        public float RestepShift;      // 옮길 때 기준 위치에서 벗어날 수 있는 최대 거리
        public float LookLeanDegrees;  // 플레이어 쪽으로 기울이는 최대 각도
        public float LookRange;        // 이 거리 안에서 가까울수록 더 기울인다
        public float CrouchDepth;      // 공격 예고 중 몸을 낮추는 깊이
        public float SpringHeight;     // 찍는 순간 튕겨 오르는 높이
        public float SpringRiseTime;   // 낮은 자세에서 튕겨 오르기까지 걸리는 시간
        public float SpringDecayTime;  // 튕겨 오른 뒤 원래 높이로 돌아오는 시간
    }

    public static class LifeMotion {
        // 위아래 숨쉬기 + 약한 좌우 흔들림(서로 다른 주기라 반복이 눈에 덜 띈다).
        public static Vec2 Idle(float time, LifeTuning t) {
            var x = Wave(time, t.SwayAmplitudeX, t.SwayPeriodX);
            var y = Wave(time * 1.0f + 0.7f, t.BreathAmplitudeY, t.BreathPeriodY);
            return new Vec2(x, y);
        }

        // 공격 예고 중에는 낮췄다가(Telegraph), 찍는 순간(Stab) 튕기듯 올리고(Stuck 앞부분에서 가라앉음).
        public static float AttackY(SpiderState state, float progress, float elapsed, LifeTuning t) {
            switch (state) {
                case SpiderState.Telegraph:
                    return -t.CrouchDepth * Easing.EaseOut(progress);
                case SpiderState.Stab: {
                    var rise = t.SpringRiseTime <= 0f ? 1f : Easing.EaseOut(elapsed / t.SpringRiseTime);
                    return -t.CrouchDepth + (t.CrouchDepth + t.SpringHeight) * rise;
                }
                case SpiderState.Stuck: {
                    var decay = t.SpringDecayTime <= 0f ? 1f : Easing.Smooth(elapsed / t.SpringDecayTime);
                    return t.SpringHeight * (1f - decay);
                }
                default:
                    return 0f;
            }
        }

        // 몸 위치가 고정점 기준 MaxOffset을 넘지 않게 한다.
        public static Vec2 Clamp(Vec2 offset, float max) {
            return new Vec2(Math.Clamp(offset.X, -max, max), Math.Clamp(offset.Y, -max, max));
        }

        // 쉬는 동안 다리마다 다른 박자로 발끝을 살짝 든다: 한 주기의 앞쪽 duration 동안만 부드럽게 올랐다 내려온다.
        public static float ToeLift(float time, int leg, LifeTuning t) {
            var period = Math.Max(0.2f, t.ToeLiftPeriod + leg * t.ToePeriodSpread);
            var phase = (time + leg * 0.9f) % period;
            if (t.ToeLiftDuration <= 0f || phase >= t.ToeLiftDuration)
                return 0f;

            return t.ToeLiftHeight * MathF.Sin(MathF.PI * phase / t.ToeLiftDuration);
        }

        // 플레이어 쪽으로 기울인다: 플레이어가 오른쪽이면 시계 방향(-). 가까울수록(range 안) 더 기울인다.
        public static float LookLean(float playerX, float bodyX, float range, float maxDegrees) {
            var dx = playerX - bodyX;
            if (range <= 0f)
                return 0f;

            var closeness = 1f - Easing.Clamp01(MathF.Abs(dx) / range);
            return -MathF.Sign(dx) * maxDegrees * closeness;
        }

        private static float Wave(float time, float amplitude, float period) {
            return period <= 0f ? 0f : amplitude * MathF.Sin(time / period * MathF.PI * 2f);
        }
    }

    // 가끔(min~max초 무작위) 한 다리가 발 위치를 옮겨 딛게 하는 시계. true가 나오면 한 번 옮긴다.
    public sealed class RestepClock {
        private readonly float _min;
        private readonly float _max;
        private float _remaining;

        public RestepClock(float min, float max, Func<float> unitRandom) {
            _min = Math.Min(min, max);
            _max = Math.Max(min, max);
            _remaining = Next(unitRandom);
        }

        public bool Step(float deltaTime, bool active, Func<float> unitRandom) {
            if (!active)
                return false;

            _remaining -= deltaTime;
            if (_remaining > 0f)
                return false;

            _remaining = Next(unitRandom);
            return true;
        }

        private float Next(Func<float> unitRandom) => _min + (_max - _min) * Math.Clamp(unitRandom(), 0f, 1f);
    }
}
